using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using HexSettlers.Api.Data;
using HexSettlers.Api.Hubs;
using HexSettlers.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

const string AuthCookieName = "hexsettlers_auth";
const string CorsPolicyName = "FrontendCors";
const int BcryptWorkFactor = 12;
const string GuestRestrictedMessage = "Create a free account to use friends, multiplayer, and account settings.";

var builder = WebApplication.CreateBuilder(args);

// Serialize enums as readable strings across REST & SignalR
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR().AddJsonProtocol(o =>
    o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// --- DATABASE (SQLite in dev / PostgreSQL in production) ---
var defaultConn = (builder.Configuration.GetConnectionString("Default") ?? "").Trim().Trim('"', '\'');
var envDatabaseUrl = (Environment.GetEnvironmentVariable("DATABASE_URL") ?? "").Trim().Trim('"', '\'');
var dbProvider = (builder.Configuration["Database:Provider"] ?? "").Trim();

static bool IsPostgresConnectionString(string conn) =>
    conn.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
    conn.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase) ||
    conn.StartsWith("Host=", StringComparison.OrdinalIgnoreCase) ||
    conn.StartsWith("Server=", StringComparison.OrdinalIgnoreCase);

// Prefer PostgreSQL DATABASE_URL over a leftover SQLite ConnectionStrings:Default in production
string rawConn;
if (IsPostgresConnectionString(envDatabaseUrl) && !IsPostgresConnectionString(defaultConn))
    rawConn = envDatabaseUrl;
else if (!string.IsNullOrWhiteSpace(defaultConn))
    rawConn = defaultConn;
else
    rawConn = envDatabaseUrl;

if (string.IsNullOrWhiteSpace(rawConn))
{
    if (builder.Environment.IsDevelopment())
        rawConn = "Data Source=hexsettlers.db";
    else
        throw new InvalidOperationException("ConnectionStrings:Default (or DATABASE_URL) must be configured in production.");
}

bool usePostgres =
    dbProvider.Equals("Postgres", StringComparison.OrdinalIgnoreCase) ||
    dbProvider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase) ||
    IsPostgresConnectionString(rawConn);

builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (usePostgres)
        o.UseNpgsql(NormalizePostgresConnectionString(rawConn));
    else
        o.UseSqlite(rawConn);
});

builder.Services.AddHttpClient();
builder.Services.AddSingleton<IPiiCryptoService, PiiCryptoService>();
builder.Services.AddSingleton<SecurityStampCache>();
builder.Services.AddSingleton<LoginThrottleService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddSingleton<GameManager>();

// --- FORWARDED HEADERS (reverse proxy IP & HTTPS scheme) ---
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
});

// --- EXACT-ORIGIN CORS (required for HttpOnly cookie auth + SignalR credentials) ---
var allowedOrigins = CorsOriginHelper.ResolveAllowedOrigins(builder.Configuration, builder.Environment.IsDevelopment());
var allowedOriginSet = new HashSet<string>(allowedOrigins, StringComparer.OrdinalIgnoreCase);
ILogger? corsLogger = null;

builder.Services.AddCors(o =>
{
    o.DefaultPolicyName = CorsPolicyName;
    o.AddPolicy(CorsPolicyName, p => p
        .SetIsOriginAllowed(origin =>
        {
            var allowed = CorsOriginHelper.IsOriginAllowed(origin, allowedOriginSet);
            if (!allowed && !string.IsNullOrWhiteSpace(origin))
            {
                var safeOrigin = origin.Length > 200 ? origin[..200] : origin;
                corsLogger?.LogWarning(
                    "CORS rejected Origin '{Origin}'. Configured AllowedOrigins ({Count}): {Allowed}",
                    safeOrigin, allowedOrigins.Length, string.Join(", ", allowedOrigins));
            }
            return allowed;
        })
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

// --- SECRET VALIDATION ---
var jwtKey = builder.Configuration["Jwt:Key"] ?? "";
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException("Jwt:Key must be configured and at least 32 characters long.");
if (!builder.Environment.IsDevelopment() &&
    (jwtKey.Contains("CHANGE_THIS", StringComparison.OrdinalIgnoreCase) ||
     jwtKey.Contains("DEV_", StringComparison.OrdinalIgnoreCase)))
    throw new InvalidOperationException("Jwt:Key contains a development placeholder and must be replaced in production.");

bool hasWebhook = !string.IsNullOrWhiteSpace(builder.Configuration["EmailWebhook:Url"]) ||
                  !string.IsNullOrWhiteSpace(builder.Configuration["EMAIL_WEBHOOK_URL"]);
bool hasBrevo = !string.IsNullOrWhiteSpace(builder.Configuration["Brevo:ApiKey"]) ||
                !string.IsNullOrWhiteSpace(builder.Configuration["BREVO_API_KEY"]);
bool hasResend = !string.IsNullOrWhiteSpace(builder.Configuration["Resend:ApiKey"]) ||
                 !string.IsNullOrWhiteSpace(builder.Configuration["RESEND_API_KEY"]);
bool hasSmtp = !string.IsNullOrWhiteSpace(builder.Configuration["Smtp:Host"]);
if (!builder.Environment.IsDevelopment() && !hasWebhook && !hasBrevo && !hasResend && !hasSmtp)
    throw new InvalidOperationException("Configure EmailWebhook__Url, Brevo__ApiKey, Resend__ApiKey, or Smtp__Host in production so verification emails can be sent.");

var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

// --- RATE LIMITING ---
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json";
        await ctx.HttpContext.Response.WriteAsJsonAsync(
            new { error = "Too many requests. Please wait a moment and try again." }, ct);
    };
    o.AddPolicy("auth-otp", httpCtx =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpCtx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    o.AddPolicy("auth-attempt", httpCtx =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpCtx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(5),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    o.AddPolicy("guest-auth", httpCtx =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpCtx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    o.AddPolicy("friend-request", httpCtx =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpCtx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 15,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

// --- DUAL BEARER + COOKIE JWT AUTH (supports mobile browsers that block 3rd-party cookies) ---
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true
        };
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                var authHeader = ctx.Request.Headers.Authorization.ToString();
                if (!string.IsNullOrEmpty(authHeader) &&
                    authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    var bearer = authHeader["Bearer ".Length..].Trim();
                    if (!string.IsNullOrEmpty(bearer))
                        ctx.Token = bearer;
                }
                else if (ctx.Request.Cookies.TryGetValue(AuthCookieName, out var cookieToken) &&
                         !string.IsNullOrEmpty(cookieToken))
                {
                    ctx.Token = cookieToken;
                }
                else if (ctx.HttpContext.Request.Path.StartsWithSegments("/hubs") &&
                         ctx.Request.Query.TryGetValue("access_token", out var accessToken) &&
                         !string.IsNullOrEmpty(accessToken))
                {
                    ctx.Token = accessToken;
                }
                return Task.CompletedTask;
            },
            OnTokenValidated = async ctx =>
            {
                var idClaim = ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var tokenStamp = ctx.Principal?.FindFirstValue("sst");
                if (!int.TryParse(idClaim, out var userId) || string.IsNullOrEmpty(tokenStamp))
                {
                    ctx.Fail("Session token is invalid.");
                    return;
                }

                var stampCache = ctx.HttpContext.RequestServices.GetRequiredService<SecurityStampCache>();
                var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var currentStamp = await stampCache.GetCurrentStampAsync(userId, db, ctx.HttpContext.RequestAborted);
                if (currentStamp == null || !string.Equals(tokenStamp, currentStamp, StringComparison.Ordinal))
                {
                    ctx.Fail("Session revoked or expired.");
                }
            }
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();
corsLogger = app.Logger;

if (!app.Environment.IsDevelopment() && !usePostgres)
{
    app.Logger.LogError(
        "CRITICAL: Running SQLite in Production! On Render or containerized hosts with ephemeral filesystems, " +
        "all player accounts and data will be WIPED on every idle spin-down or redeploy. " +
        "Attach a persistent PostgreSQL database (e.g. Render Postgres, Neon, or Supabase) and set DATABASE_URL.");
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var crypto = scope.ServiceProvider.GetRequiredService<IPiiCryptoService>();
    if (db.Database.GetMigrations().Any())
        db.Database.Migrate();
    else
        db.Database.EnsureCreated();

    await DatabaseSchemaMigrator.EnsureSchemaAndMigrateAsync(db, crypto, app.Logger);
}

app.Logger.LogInformation("CORS policy '{Policy}' configured for {Count} origin(s): {Origins}",
    CorsPolicyName, allowedOrigins.Length, string.Join(", ", allowedOrigins));

app.UseForwardedHeaders();

// Standard HTTP security headers
app.Use(async (ctx, next) =>
{
    var headers = ctx.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    if (!app.Environment.IsDevelopment() && ctx.Request.IsHttps)
        headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
    await next();
});

// Ensure unhandled 500 exceptions never drop CORS headers on cross-origin fetches
app.UseExceptionHandler(errApp =>
{
    errApp.Run(async context =>
    {
        var corsService = context.RequestServices.GetRequiredService<ICorsService>();
        var corsPolicyProvider = context.RequestServices.GetRequiredService<ICorsPolicyProvider>();
        var policy = await corsPolicyProvider.GetPolicyAsync(context, CorsPolicyName);
        if (policy != null)
        {
            var corsResult = corsService.EvaluatePolicy(context, policy);
            corsService.ApplyResult(corsResult, context.Response);
        }

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { error = "An unexpected server error occurred." });
    });
});

app.UseRouting();
app.UseCors(CorsPolicyName);

// CSRF defense for cookie-authenticated state-changing API requests (Bearer requests are exempt)
app.Use(async (ctx, next) =>
{
    var method = ctx.Request.Method;
    bool isMutation = HttpMethods.IsPost(method) || HttpMethods.IsPut(method) ||
                      HttpMethods.IsPatch(method) || HttpMethods.IsDelete(method);
    if (isMutation && ctx.Request.Path.StartsWithSegments("/api"))
    {
        var authHeader = ctx.Request.Headers.Authorization.ToString();
        bool hasBearer = authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase);
        bool hasCookie = ctx.Request.Cookies.ContainsKey(AuthCookieName);
        if (hasCookie && !hasBearer)
        {
            bool hasCustomHeader = ctx.Request.Headers.ContainsKey("X-Requested-With");
            bool isJson = (ctx.Request.ContentType ?? "").StartsWith("application/json", StringComparison.OrdinalIgnoreCase);
            if (!hasCustomHeader && !isJson)
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                await ctx.Response.WriteAsJsonAsync(new { error = "Cross-site request blocked." });
                return;
            }
        }
    }
    await next();
});

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

static bool IsGuestPrincipal(ClaimsPrincipal cp) =>
    string.Equals(cp.FindFirstValue("guest"), "1", StringComparison.Ordinal);

static string GenerateGuestUsername(int suffixLength = 4)
{
    const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    var chars = new char[suffixLength];
    for (int i = 0; i < suffixLength; i++)
        chars[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
    return $"Guest-{new string(chars)}";
}

string CreateJwt(User user, IPiiCryptoService crypto)
{
    var username = crypto.Decrypt(user.Username);
    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Name, username),
        new("sst", user.SecurityStamp ?? "")
    };
    if (user.IsGuest)
        claims.Add(new Claim("guest", "1"));
    var hours = builder.Configuration.GetValue<int>("Jwt:ExpiryHours", 72);
    var token = new JwtSecurityToken(
        issuer: builder.Configuration["Jwt:Issuer"],
        audience: builder.Configuration["Jwt:Audience"],
        claims: claims,
        expires: DateTime.UtcNow.AddHours(hours),
        signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));
    return new JwtSecurityTokenHandler().WriteToken(token);
}

object ToUserDto(User user, IPiiCryptoService crypto) => new
{
    user.Id,
    Username = crypto.Decrypt(user.Username),
    Email = crypto.Decrypt(user.Email),
    user.Wins,
    user.GamesPlayed,
    user.IsGuest
};

CookieOptions BuildAuthCookieOptions(HttpContext httpCtx, TimeSpan? maxAge)
{
    var defaultSameSite = app.Environment.IsDevelopment() ? SameSiteMode.Lax : SameSiteMode.None;
    var sameSiteRaw = builder.Configuration["Auth:CookieSameSite"];
    var sameSite = !string.IsNullOrWhiteSpace(sameSiteRaw) &&
                   Enum.TryParse<SameSiteMode>(sameSiteRaw, ignoreCase: true, out var parsed)
        ? parsed
        : defaultSameSite;
    bool secure = builder.Configuration.GetValue<bool?>("Auth:CookieSecure")
        ?? (!app.Environment.IsDevelopment() || httpCtx.Request.IsHttps);
    if (sameSite == SameSiteMode.None)
        secure = true;

    var opts = new CookieOptions
    {
        HttpOnly = true,
        Secure = secure,
        SameSite = sameSite,
        Path = "/",
        IsEssential = true
    };
    if (maxAge.HasValue)
        opts.MaxAge = maxAge.Value;
    return opts;
}

void SetAuthCookie(HttpContext httpCtx, string token)
{
    var hours = builder.Configuration.GetValue<int>("Jwt:ExpiryHours", 168);
    httpCtx.Response.Cookies.Append(AuthCookieName, token, BuildAuthCookieOptions(httpCtx, TimeSpan.FromHours(hours)));
}

static bool IsValidEmail(string email)
{
    if (string.IsNullOrWhiteSpace(email) || email.Length > 254)
        return false;
    var at = email.IndexOf('@');
    if (at <= 0 || at != email.LastIndexOf('@') || at >= email.Length - 3)
        return false;
    var domain = email[(at + 1)..];
    return domain.Contains('.') && !domain.StartsWith('.') && !domain.EndsWith('.');
}

// --- HEALTH ENDPOINT ---
app.MapGet("/health", async (AppDbContext db, CancellationToken ct) =>
{
    bool ok = await db.Database.CanConnectAsync(ct);
    var provider = usePostgres ? "postgresql" : "sqlite";
    return ok
        ? Results.Ok(new { status = "healthy", database = "ok", databaseProvider = provider, persistentStorage = usePostgres, utc = DateTime.UtcNow })
        : Results.Json(new { status = "unhealthy", database = "unreachable", databaseProvider = provider, persistentStorage = usePostgres }, statusCode: StatusCodes.Status503ServiceUnavailable);
});

// --- AUTH ENDPOINTS ---
app.MapPost("/api/auth/register", async (RegisterReq req, AppDbContext db, IEmailService mail, IPiiCryptoService crypto) =>
{
    var email = (req.Email ?? "").Trim().ToLowerInvariant();
    var username = (req.Username ?? "").Trim();
    var password = req.Password ?? "";
    if (!IsValidEmail(email) || username.Length < 3 || username.Length > 24 || password.Length < 8 || password.Length > 128)
        return Results.BadRequest(new { error = "Provide a valid email, username (3-24 chars), and password (8-128 chars)." });

    var emailHash = crypto.ComputeEmailHash(email);
    var usernameHash = crypto.ComputeUsernameHash(username);
    var now = DateTime.UtcNow;

    var stalePendings = await db.PendingRegistrations
        .Where(p => p.ExpiresAtUtc < now && (p.EmailHash == emailHash || p.UsernameHash == usernameHash))
        .ToListAsync();
    if (stalePendings.Count > 0)
    {
        db.PendingRegistrations.RemoveRange(stalePendings);
        await db.SaveChangesAsync();
    }

    if (await db.Users.AnyAsync(u => u.EmailHash == emailHash))
        return Results.Conflict(new { error = "Email already registered." });
    if (await db.Users.AnyAsync(u => u.UsernameHash == usernameHash))
        return Results.Conflict(new { error = "Username already taken." });
    if (await db.PendingRegistrations.AnyAsync(p => p.EmailHash != emailHash && p.UsernameHash == usernameHash))
        return Results.Conflict(new { error = "Username already taken." });

    var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    var pending = await db.PendingRegistrations.FirstOrDefaultAsync(p => p.EmailHash == emailHash);
    if (pending != null && (now - pending.LastSentAtUtc).TotalSeconds < 60)
        return Results.BadRequest(new { error = "Please wait 60 seconds before requesting another code." });

    bool isNewPending = pending == null;
    var prevLastSent = pending != null
        ? DateTime.SpecifyKind(pending.LastSentAtUtc, DateTimeKind.Utc)
        : DateTime.UnixEpoch;
    if (pending == null)
    {
        pending = new PendingRegistration
        {
            EmailHash = emailHash
        };
        db.PendingRegistrations.Add(pending);
    }
    pending.Email = crypto.Encrypt(email);
    pending.EmailHash = emailHash;
    pending.Username = crypto.Encrypt(username);
    pending.UsernameHash = usernameHash;
    pending.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password, workFactor: BcryptWorkFactor);
    pending.CodeHash = crypto.HashOtp(code, $"verify:{emailHash}");
    pending.ExpiresAtUtc = now.AddMinutes(10);
    pending.Attempts = 0;
    pending.LastSentAtUtc = now;

    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException)
    {
        return Results.Conflict(new { error = "Email or username already in use." });
    }

    try
    {
        await mail.SendVerificationCodeAsync(email, username, code);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Failed to deliver verification email to {Email}", crypto.MaskEmail(email));
        try
        {
            if (isNewPending)
                db.PendingRegistrations.Remove(pending);
            else
                pending.LastSentAtUtc = prevLastSent;
            await db.SaveChangesAsync();
        }
        catch (Exception rollbackEx)
        {
            app.Logger.LogWarning(rollbackEx, "Failed to roll back pending registration timestamp for {Email}", crypto.MaskEmail(email));
        }
        return Results.Json(
            new { error = "Could not send verification email. Verify your email address or server email settings." },
            statusCode: StatusCodes.Status502BadGateway);
    }
    var msg = app.Environment.IsDevelopment()
        ? "Verification code sent. Check your email (or backend console if SMTP is unset)."
        : "Verification code sent. Check your email.";
    return Results.Ok(new { message = msg });
}).RequireRateLimiting("auth-otp");

app.MapPost("/api/auth/resend", async (ResendReq req, AppDbContext db, IEmailService mail, IPiiCryptoService crypto) =>
{
    var email = (req.Email ?? "").Trim().ToLowerInvariant();
    var emailHash = crypto.ComputeEmailHash(email);
    var pending = await db.PendingRegistrations.FirstOrDefaultAsync(p => p.EmailHash == emailHash);
    if (pending == null) return Results.NotFound(new { error = "No pending registration for this email." });
    if ((DateTime.UtcNow - pending.LastSentAtUtc).TotalSeconds < 60)
        return Results.BadRequest(new { error = "Wait 60 seconds before resending." });

    var prevLastSent = DateTime.SpecifyKind(pending.LastSentAtUtc, DateTimeKind.Utc);
    var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    pending.CodeHash = crypto.HashOtp(code, $"verify:{pending.EmailHash}");
    pending.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10);
    pending.Attempts = 0;
    pending.LastSentAtUtc = DateTime.UtcNow;
    await db.SaveChangesAsync();
    try
    {
        await mail.SendVerificationCodeAsync(crypto.Decrypt(pending.Email), crypto.Decrypt(pending.Username), code);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Failed to deliver verification email to {Email}", crypto.MaskEmail(email));
        try
        {
            pending.LastSentAtUtc = prevLastSent;
            await db.SaveChangesAsync();
        }
        catch (Exception rollbackEx)
        {
            app.Logger.LogWarning(rollbackEx, "Failed to roll back resend timestamp for {Email}", crypto.MaskEmail(email));
        }
        return Results.Json(
            new { error = "Could not send verification email. Verify your email address or server email settings." },
            statusCode: StatusCodes.Status502BadGateway);
    }
    return Results.Ok(new { message = "New verification code sent." });
}).RequireRateLimiting("auth-otp");

app.MapPost("/api/auth/verify", async (VerifyReq req, HttpContext httpCtx, AppDbContext db, IPiiCryptoService crypto) =>
{
    var email = (req.Email ?? "").Trim().ToLowerInvariant();
    var emailHash = crypto.ComputeEmailHash(email);
    var pending = await db.PendingRegistrations.FirstOrDefaultAsync(p => p.EmailHash == emailHash);
    if (pending == null) return Results.NotFound(new { error = "No pending registration found." });
    if (pending.ExpiresAtUtc < DateTime.UtcNow)
    {
        db.PendingRegistrations.Remove(pending);
        await db.SaveChangesAsync();
        return Results.BadRequest(new { error = "Code expired. Please register again." });
    }
    if (pending.Attempts >= 5)
        return Results.BadRequest(new { error = "Too many invalid attempts. Resend a new code." });

    var inputHash = Encoding.UTF8.GetBytes(crypto.HashOtp((req.Code ?? "").Trim(), $"verify:{pending.EmailHash}"));
    var storedHash = Encoding.UTF8.GetBytes(pending.CodeHash);
    if (!CryptographicOperations.FixedTimeEquals(inputHash, storedHash))
    {
        pending.Attempts++;
        await db.SaveChangesAsync();
        return Results.BadRequest(new { error = $"Invalid code. {5 - pending.Attempts} attempts remaining." });
    }

    if (await db.Users.AnyAsync(u => u.EmailHash == pending.EmailHash || u.UsernameHash == pending.UsernameHash))
    {
        db.PendingRegistrations.Remove(pending);
        await db.SaveChangesAsync();
        return Results.Conflict(new { error = "Email or username already registered." });
    }

    // Account enters Users table ONLY after verified code
    var user = new User
    {
        Email = pending.Email,
        EmailHash = pending.EmailHash,
        Username = pending.Username,
        UsernameHash = pending.UsernameHash,
        PasswordHash = pending.PasswordHash,
        SecurityStamp = Guid.NewGuid().ToString("N")
    };
    db.Users.Add(user);
    db.PendingRegistrations.Remove(pending);
    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException)
    {
        return Results.Conflict(new { error = "Email or username already registered." });
    }

    var token = CreateJwt(user, crypto);
    SetAuthCookie(httpCtx, token);
    return Results.Ok(new
    {
        token,
        user = ToUserDto(user, crypto)
    });
}).RequireRateLimiting("auth-attempt");

app.MapPost("/api/auth/login", async (LoginReq req, HttpContext httpCtx, AppDbContext db, IPiiCryptoService crypto, LoginThrottleService loginThrottle) =>
{
    var identifier = (req.Identifier ?? "").Trim().ToLowerInvariant();
    if (string.IsNullOrEmpty(identifier) || string.IsNullOrEmpty(req.Password))
        return Results.Json(
            new { error = "Invalid username, email, or password." },
            statusCode: StatusCodes.Status401Unauthorized);

    var emailHash = crypto.ComputeEmailHash(identifier);
    var usernameHash = crypto.ComputeUsernameHash(identifier);
    bool emailLocked = loginThrottle.IsLockedOut(emailHash, out var retry1);
    bool usernameLocked = loginThrottle.IsLockedOut(usernameHash, out var retry2);
    if (emailLocked || usernameLocked)
    {
        int retry = Math.Max(retry1, retry2);
        httpCtx.Response.Headers.RetryAfter = retry.ToString();
        return Results.Json(
            new
            {
                error = $"Too many failed login attempts (5 max). Try again in {Math.Max(1, (int)Math.Ceiling(retry / 60.0))} minute(s) or reset your password.",
                retryAfterSeconds = retry
            },
            statusCode: StatusCodes.Status429TooManyRequests);
    }

    var user = await db.Users.FirstOrDefaultAsync(u =>
        u.EmailHash == emailHash || u.UsernameHash == usernameHash);
    if (user == null || user.IsGuest || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
    {
        var throttleKeys = new HashSet<string>(StringComparer.Ordinal) { emailHash, usernameHash };
        if (user != null)
        {
            if (!string.IsNullOrEmpty(user.EmailHash)) throttleKeys.Add(user.EmailHash);
            if (!string.IsNullOrEmpty(user.UsernameHash)) throttleKeys.Add(user.UsernameHash);
        }

        int minRemaining = LoginThrottleService.MaxFailedAttempts;
        int maxRetry = 0;
        foreach (var key in throttleKeys)
        {
            int remaining = loginThrottle.RecordFailure(key);
            if (remaining < minRemaining) minRemaining = remaining;
            if (remaining == 0 && loginThrottle.IsLockedOut(key, out var keyRetry) && keyRetry > maxRetry)
                maxRetry = keyRetry;
        }

        if (minRemaining == 0)
        {
            int retry = maxRetry > 0 ? maxRetry : (int)LoginThrottleService.LockoutWindow.TotalSeconds;
            httpCtx.Response.Headers.RetryAfter = retry.ToString();
            return Results.Json(
                new
                {
                    error = $"Too many failed login attempts (5 max). Try again in {Math.Max(1, (int)Math.Ceiling(retry / 60.0))} minute(s) or reset your password.",
                    retryAfterSeconds = retry
                },
                statusCode: StatusCodes.Status429TooManyRequests);
        }

        return Results.Json(
            new { error = "Invalid username, email, or password." },
            statusCode: StatusCodes.Status401Unauthorized);
    }

    loginThrottle.Clear(emailHash);
    loginThrottle.Clear(usernameHash);
    loginThrottle.Clear(user.EmailHash);
    loginThrottle.Clear(user.UsernameHash);

    var token = CreateJwt(user, crypto);
    SetAuthCookie(httpCtx, token);
    return Results.Ok(new
    {
        token,
        user = ToUserDto(user, crypto)
    });
}).RequireRateLimiting("auth-attempt");

app.MapPost("/api/auth/guest", async (
    HttpContext httpCtx,
    AppDbContext db,
    IPiiCryptoService crypto,
    SecurityStampCache stampCache,
    GameManager gm) =>
{
    try
    {
        var staleCutoff = DateTime.UtcNow.AddHours(-24);
        var staleGuests = await db.Users
            .Where(u => u.IsGuest && u.CreatedAtUtc < staleCutoff)
            .Take(50)
            .ToListAsync();
        if (staleGuests.Count > 0)
        {
            var purgeable = staleGuests.Where(u => !gm.HasActiveGame(u.Id) && !gm.IsOnline(u.Id)).ToList();
            if (purgeable.Count > 0)
            {
                var purgeIds = purgeable.Select(u => u.Id).ToList();
                var strayFriendships = await db.Friendships
                    .Where(f => purgeIds.Contains(f.RequesterId) || purgeIds.Contains(f.AddresseeId))
                    .ToListAsync();
                if (strayFriendships.Count > 0)
                    db.Friendships.RemoveRange(strayFriendships);
                db.Users.RemoveRange(purgeable);
                await db.SaveChangesAsync();
                foreach (var uid in purgeIds)
                    stampCache.Invalidate(uid);
            }
        }
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Opportunistic stale guest cleanup failed.");
        db.ChangeTracker.Clear();
    }

    var randomPassword = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));
    var passwordHash = BCrypt.Net.BCrypt.HashPassword(randomPassword, workFactor: 4);

    User? createdUser = null;
    for (int saveAttempt = 0; saveAttempt < 3; saveAttempt++)
    {
        string guestUsername = GenerateGuestUsername(4);
        string guestUsernameHash = crypto.ComputeUsernameHash(guestUsername);
        for (int nameAttempt = 0; nameAttempt < 10; nameAttempt++)
        {
            bool taken = await db.Users.AnyAsync(u => u.UsernameHash == guestUsernameHash) ||
                         await db.PendingRegistrations.AnyAsync(p => p.UsernameHash == guestUsernameHash);
            if (!taken)
                break;
            guestUsername = GenerateGuestUsername(nameAttempt >= 8 ? 6 : 4);
            guestUsernameHash = crypto.ComputeUsernameHash(guestUsername);
        }

        var guestEmail = $"guest-{Guid.NewGuid():N}@guest.local";
        var guestEmailHash = crypto.ComputeEmailHash(guestEmail);
        var candidate = new User
        {
            Email = crypto.Encrypt(guestEmail),
            EmailHash = guestEmailHash,
            Username = crypto.Encrypt(guestUsername),
            UsernameHash = guestUsernameHash,
            PasswordHash = passwordHash,
            SecurityStamp = Guid.NewGuid().ToString("N"),
            IsGuest = true
        };
        db.Users.Add(candidate);
        try
        {
            await db.SaveChangesAsync();
            createdUser = candidate;
            break;
        }
        catch (DbUpdateException)
        {
            db.Entry(candidate).State = EntityState.Detached;
        }
    }

    if (createdUser == null)
        return Results.Json(
            new { error = "Could not create guest session. Please try again." },
            statusCode: StatusCodes.Status503ServiceUnavailable);

    stampCache.Set(createdUser.Id, createdUser.SecurityStamp);
    var token = CreateJwt(createdUser, crypto);
    SetAuthCookie(httpCtx, token);
    return Results.Ok(new
    {
        token,
        user = ToUserDto(createdUser, crypto)
    });
}).RequireRateLimiting("guest-auth");

app.MapPost("/api/auth/forgot-password", async (ForgotPasswordReq req, AppDbContext db, IEmailService mail, IPiiCryptoService crypto) =>
{
    var identifier = (req.Identifier ?? "").Trim().ToLowerInvariant();
    if (string.IsNullOrWhiteSpace(identifier))
        return Results.BadRequest(new { error = "Enter your email address or username." });

    const string genericMessage = "If an account exists for that email or username, a 6-digit reset code has been sent.";
    var devSuffix = app.Environment.IsDevelopment() ? " (Check backend console if SMTP/Resend is unset.)" : "";

    var emailHash = crypto.ComputeEmailHash(identifier);
    var usernameHash = crypto.ComputeUsernameHash(identifier);
    var user = await db.Users.FirstOrDefaultAsync(u =>
        u.EmailHash == emailHash || u.UsernameHash == usernameHash);

    if (user == null || user.IsGuest)
        return Results.Ok(new { message = genericMessage + devSuffix });

    var now = DateTime.UtcNow;
    var existing = await db.PasswordResetRequests.FirstOrDefaultAsync(r => r.UserId == user.Id);
    if (existing != null && (now - existing.LastSentAtUtc).TotalSeconds < 60)
        return Results.BadRequest(new { error = "Please wait 60 seconds before requesting another reset code." });

    bool isNew = existing == null;
    var prevLastSent = existing != null
        ? DateTime.SpecifyKind(existing.LastSentAtUtc, DateTimeKind.Utc)
        : DateTime.UnixEpoch;
    var prevCodeHash = existing?.CodeHash ?? "";
    var prevExpires = existing?.ExpiresAtUtc ?? DateTime.UnixEpoch;
    var prevAttempts = existing?.Attempts ?? 0;

    var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    if (existing == null)
    {
        existing = new PasswordResetRequest { UserId = user.Id };
        db.PasswordResetRequests.Add(existing);
    }
    existing.EmailHash = user.EmailHash;
    existing.CodeHash = crypto.HashOtp(code, $"reset:{user.Id}");
    existing.ExpiresAtUtc = now.AddMinutes(10);
    existing.Attempts = 0;
    existing.LastSentAtUtc = now;

    await db.SaveChangesAsync();

    var plainEmail = crypto.Decrypt(user.Email);
    var plainUsername = crypto.Decrypt(user.Username);
    try
    {
        await mail.SendPasswordResetCodeAsync(plainEmail, plainUsername, code);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Failed to deliver password reset email to {Email}", crypto.MaskEmail(plainEmail));
        try
        {
            if (isNew)
            {
                db.PasswordResetRequests.Remove(existing);
            }
            else
            {
                existing.CodeHash = prevCodeHash;
                existing.ExpiresAtUtc = prevExpires;
                existing.Attempts = prevAttempts;
                existing.LastSentAtUtc = prevLastSent;
            }
            await db.SaveChangesAsync();
        }
        catch (Exception rollbackEx)
        {
            app.Logger.LogWarning(rollbackEx, "Failed to roll back password reset request for user {UserId}", user.Id);
        }
        return Results.Json(
            new { error = "Could not send password reset email. Verify server email settings and try again." },
            statusCode: StatusCodes.Status502BadGateway);
    }

    return Results.Ok(new { message = genericMessage + devSuffix });
}).RequireRateLimiting("auth-otp");

app.MapPost("/api/auth/reset-password", async (ResetPasswordReq req, HttpContext httpCtx, AppDbContext db, IPiiCryptoService crypto, SecurityStampCache stampCache, GameManager gm, LoginThrottleService loginThrottle) =>
{
    var identifier = (req.Identifier ?? "").Trim().ToLowerInvariant();
    var code = (req.Code ?? "").Trim();
    var newPassword = req.NewPassword ?? "";

    if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(code))
        return Results.BadRequest(new { error = "Enter your email/username and the 6-digit reset code." });
    if (newPassword.Length < 8 || newPassword.Length > 128)
        return Results.BadRequest(new { error = "New password must be between 8 and 128 characters." });

    var emailHash = crypto.ComputeEmailHash(identifier);
    var usernameHash = crypto.ComputeUsernameHash(identifier);
    var user = await db.Users.FirstOrDefaultAsync(u =>
        u.EmailHash == emailHash || u.UsernameHash == usernameHash);
    if (user == null || user.IsGuest)
        return Results.BadRequest(new { error = "Invalid or expired reset code." });

    var resetReq = await db.PasswordResetRequests.FirstOrDefaultAsync(r => r.UserId == user.Id);
    if (resetReq == null)
        return Results.BadRequest(new { error = "Invalid or expired reset code." });

    if (resetReq.ExpiresAtUtc < DateTime.UtcNow)
    {
        db.PasswordResetRequests.Remove(resetReq);
        await db.SaveChangesAsync();
        return Results.BadRequest(new { error = "Reset code expired. Please request a new code." });
    }

    if (resetReq.Attempts >= 5)
        return Results.BadRequest(new { error = "Too many invalid attempts. Request a new reset code." });

    var inputHash = Encoding.UTF8.GetBytes(crypto.HashOtp(code, $"reset:{user.Id}"));
    var storedHash = Encoding.UTF8.GetBytes(resetReq.CodeHash);
    if (!CryptographicOperations.FixedTimeEquals(inputHash, storedHash))
    {
        resetReq.Attempts++;
        await db.SaveChangesAsync();
        return Results.BadRequest(new { error = $"Invalid code. {5 - resetReq.Attempts} attempts remaining." });
    }

    user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword, workFactor: BcryptWorkFactor);
    user.SecurityStamp = Guid.NewGuid().ToString("N");
    db.PasswordResetRequests.Remove(resetReq);
    await db.SaveChangesAsync();

    stampCache.Set(user.Id, user.SecurityStamp);
    gm.RevokeStaleSessions(user.Id, user.SecurityStamp);
    loginThrottle.Clear(emailHash);
    loginThrottle.Clear(usernameHash);
    loginThrottle.Clear(user.EmailHash);
    loginThrottle.Clear(user.UsernameHash);

    var token = CreateJwt(user, crypto);
    SetAuthCookie(httpCtx, token);
    return Results.Ok(new
    {
        token,
        user = ToUserDto(user, crypto),
        message = "Password updated successfully."
    });
}).RequireRateLimiting("auth-attempt");

app.MapPost("/api/auth/logout", (HttpContext httpCtx) =>
{
    httpCtx.Response.Cookies.Delete(AuthCookieName, BuildAuthCookieOptions(httpCtx, null));
    return Results.Ok(new { ok = true });
});

app.MapGet("/api/auth/me", async (ClaimsPrincipal cp, HttpContext httpCtx, AppDbContext db, IPiiCryptoService crypto) =>
{
    int id = int.Parse(cp.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var user = await db.Users.FindAsync(id);
    if (user == null)
    {
        httpCtx.Response.Cookies.Delete(AuthCookieName, BuildAuthCookieOptions(httpCtx, null));
        return Results.Json(new { error = "Session is no longer valid." }, statusCode: StatusCodes.Status401Unauthorized);
    }

    var tokenStamp = cp.FindFirstValue("sst");
    if (!string.IsNullOrEmpty(tokenStamp) &&
        !string.Equals(tokenStamp, user.SecurityStamp, StringComparison.Ordinal))
    {
        httpCtx.Response.Cookies.Delete(AuthCookieName, BuildAuthCookieOptions(httpCtx, null));
        return Results.Json(new { error = "Session expired due to a password change. Please sign in again." }, statusCode: StatusCodes.Status401Unauthorized);
    }

    return Results.Ok(ToUserDto(user, crypto));
}).RequireAuthorization();

app.MapPost("/api/auth/change-username", async (
    ChangeUsernameReq req,
    ClaimsPrincipal cp,
    HttpContext httpCtx,
    AppDbContext db,
    GameManager gm,
    IPiiCryptoService crypto) =>
{
    if (IsGuestPrincipal(cp))
        return Results.Json(new { error = GuestRestrictedMessage }, statusCode: StatusCodes.Status403Forbidden);

    var newUsername = (req.NewUsername ?? "").Trim();
    if (newUsername.Length < 3 || newUsername.Length > 24)
        return Results.BadRequest(new { error = "Username must be between 3 and 24 characters." });

    int id = int.Parse(cp.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var user = await db.Users.FindAsync(id);
    if (user == null)
        return Results.Json(new { error = "Session is no longer valid." }, statusCode: StatusCodes.Status401Unauthorized);
    if (user.IsGuest)
        return Results.Json(new { error = GuestRestrictedMessage }, statusCode: StatusCodes.Status403Forbidden);

    var tokenStamp = cp.FindFirstValue("sst");
    if (!string.IsNullOrEmpty(tokenStamp) &&
        !string.Equals(tokenStamp, user.SecurityStamp, StringComparison.Ordinal))
        return Results.Json(new { error = "Session expired. Please sign in again." }, statusCode: StatusCodes.Status401Unauthorized);

    var currentPlain = crypto.Decrypt(user.Username);
    var newHash = crypto.ComputeUsernameHash(newUsername);
    if (newHash == user.UsernameHash && string.Equals(currentPlain, newUsername, StringComparison.Ordinal))
        return Results.BadRequest(new { error = "That is already your current username." });

    if (newHash != user.UsernameHash)
    {
        var now = DateTime.UtcNow;
        if (await db.Users.AnyAsync(u => u.Id != user.Id && u.UsernameHash == newHash))
            return Results.Conflict(new { error = "Username already taken." });
        if (await db.PendingRegistrations.AnyAsync(p => p.ExpiresAtUtc >= now && p.UsernameHash == newHash))
            return Results.Conflict(new { error = "Username already taken." });
    }

    user.Username = crypto.Encrypt(newUsername);
    user.UsernameHash = newHash;
    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException)
    {
        return Results.Conflict(new { error = "Username already taken." });
    }

    gm.UpdateLobbyUsername(user.Id, newUsername);

    var token = CreateJwt(user, crypto);
    SetAuthCookie(httpCtx, token);
    return Results.Ok(new
    {
        token,
        user = ToUserDto(user, crypto),
        message = "Username updated successfully."
    });
}).RequireAuthorization().RequireRateLimiting("auth-attempt");

app.MapPost("/api/auth/change-password/request", async (
    ClaimsPrincipal cp,
    AppDbContext db,
    IEmailService mail,
    IPiiCryptoService crypto) =>
{
    if (IsGuestPrincipal(cp))
        return Results.Json(new { error = GuestRestrictedMessage }, statusCode: StatusCodes.Status403Forbidden);

    int id = int.Parse(cp.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var user = await db.Users.FindAsync(id);
    if (user == null)
        return Results.Json(new { error = "Session is no longer valid." }, statusCode: StatusCodes.Status401Unauthorized);
    if (user.IsGuest)
        return Results.Json(new { error = GuestRestrictedMessage }, statusCode: StatusCodes.Status403Forbidden);

    var tokenStamp = cp.FindFirstValue("sst");
    if (!string.IsNullOrEmpty(tokenStamp) &&
        !string.Equals(tokenStamp, user.SecurityStamp, StringComparison.Ordinal))
        return Results.Json(new { error = "Session expired. Please sign in again." }, statusCode: StatusCodes.Status401Unauthorized);

    var now = DateTime.UtcNow;
    var existing = await db.PasswordResetRequests.FirstOrDefaultAsync(r => r.UserId == user.Id);
    if (existing != null && (now - existing.LastSentAtUtc).TotalSeconds < 60)
        return Results.BadRequest(new { error = "Please wait 60 seconds before requesting another verification code." });

    bool isNew = existing == null;
    var prevLastSent = existing != null ? DateTime.SpecifyKind(existing.LastSentAtUtc, DateTimeKind.Utc) : DateTime.UnixEpoch;
    var prevCodeHash = existing?.CodeHash ?? "";
    var prevExpires = existing?.ExpiresAtUtc ?? DateTime.UnixEpoch;
    var prevAttempts = existing?.Attempts ?? 0;

    var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    if (existing == null)
    {
        existing = new PasswordResetRequest { UserId = user.Id };
        db.PasswordResetRequests.Add(existing);
    }
    existing.EmailHash = user.EmailHash;
    existing.CodeHash = crypto.HashOtp(code, $"pwdchange:{user.Id}");
    existing.ExpiresAtUtc = now.AddMinutes(10);
    existing.Attempts = 0;
    existing.LastSentAtUtc = now;

    await db.SaveChangesAsync();

    var plainEmail = crypto.Decrypt(user.Email);
    var plainUsername = crypto.Decrypt(user.Username);
    try
    {
        await mail.SendPasswordResetCodeAsync(plainEmail, plainUsername, code);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Failed to deliver password change verification email to {Email}", crypto.MaskEmail(plainEmail));
        try
        {
            if (isNew)
            {
                db.PasswordResetRequests.Remove(existing);
            }
            else
            {
                existing.CodeHash = prevCodeHash;
                existing.ExpiresAtUtc = prevExpires;
                existing.Attempts = prevAttempts;
                existing.LastSentAtUtc = prevLastSent;
            }
            await db.SaveChangesAsync();
        }
        catch (Exception rollbackEx)
        {
            app.Logger.LogWarning(rollbackEx, "Failed to roll back password change request for user {UserId}", user.Id);
        }
        return Results.Json(
            new { error = "Could not send verification email. Verify server email settings and try again." },
            statusCode: StatusCodes.Status502BadGateway);
    }

    var msg = app.Environment.IsDevelopment()
        ? "6-digit verification code sent to your email. (Check backend console if email provider is unset.)"
        : "6-digit verification code sent to your email.";
    return Results.Ok(new { message = msg });
}).RequireAuthorization().RequireRateLimiting("auth-otp");

app.MapPost("/api/auth/change-password/confirm", async (
    ChangePasswordConfirmReq req,
    ClaimsPrincipal cp,
    HttpContext httpCtx,
    AppDbContext db,
    IPiiCryptoService crypto,
    SecurityStampCache stampCache,
    GameManager gm) =>
{
    if (IsGuestPrincipal(cp))
        return Results.Json(new { error = GuestRestrictedMessage }, statusCode: StatusCodes.Status403Forbidden);

    var code = (req.Code ?? "").Trim();
    var newPassword = req.NewPassword ?? "";
    var confirmPassword = req.ConfirmPassword ?? "";

    if (string.IsNullOrWhiteSpace(code))
        return Results.BadRequest(new { error = "Enter the 6-digit verification code." });
    if (newPassword.Length < 8 || newPassword.Length > 128)
        return Results.BadRequest(new { error = "New password must be between 8 and 128 characters." });
    if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
        return Results.BadRequest(new { error = "Passwords do not match." });

    int id = int.Parse(cp.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var user = await db.Users.FindAsync(id);
    if (user == null)
        return Results.Json(new { error = "Session is no longer valid." }, statusCode: StatusCodes.Status401Unauthorized);
    if (user.IsGuest)
        return Results.Json(new { error = GuestRestrictedMessage }, statusCode: StatusCodes.Status403Forbidden);

    var tokenStamp = cp.FindFirstValue("sst");
    if (!string.IsNullOrEmpty(tokenStamp) &&
        !string.Equals(tokenStamp, user.SecurityStamp, StringComparison.Ordinal))
        return Results.Json(new { error = "Session expired. Please sign in again." }, statusCode: StatusCodes.Status401Unauthorized);

    var resetReq = await db.PasswordResetRequests.FirstOrDefaultAsync(r => r.UserId == user.Id);
    if (resetReq == null)
        return Results.BadRequest(new { error = "Request a verification code first." });

    if (resetReq.ExpiresAtUtc < DateTime.UtcNow)
    {
        db.PasswordResetRequests.Remove(resetReq);
        await db.SaveChangesAsync();
        return Results.BadRequest(new { error = "Verification code expired. Please request a new code." });
    }

    if (resetReq.Attempts >= 5)
        return Results.BadRequest(new { error = "Too many invalid attempts. Request a new code." });

    var inputHash = Encoding.UTF8.GetBytes(crypto.HashOtp(code, $"pwdchange:{user.Id}"));
    var storedHash = Encoding.UTF8.GetBytes(resetReq.CodeHash);
    if (!CryptographicOperations.FixedTimeEquals(inputHash, storedHash))
    {
        resetReq.Attempts++;
        await db.SaveChangesAsync();
        return Results.BadRequest(new { error = $"Invalid code. {5 - resetReq.Attempts} attempts remaining." });
    }

    user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword, workFactor: BcryptWorkFactor);
    user.SecurityStamp = Guid.NewGuid().ToString("N");
    db.PasswordResetRequests.Remove(resetReq);
    await db.SaveChangesAsync();

    stampCache.Set(user.Id, user.SecurityStamp);
    gm.RevokeStaleSessions(user.Id, user.SecurityStamp);

    var token = CreateJwt(user, crypto);
    SetAuthCookie(httpCtx, token);
    return Results.Ok(new
    {
        token,
        user = ToUserDto(user, crypto),
        message = "Password updated successfully."
    });
}).RequireAuthorization().RequireRateLimiting("auth-attempt");

// --- FRIENDS ENDPOINTS ---
app.MapGet("/api/friends", async (ClaimsPrincipal cp, AppDbContext db, GameManager gm, IPiiCryptoService crypto) =>
{
    if (IsGuestPrincipal(cp))
    {
        return Results.Ok(new
        {
            friends = Array.Empty<object>(),
            incoming = Array.Empty<object>(),
            outgoing = Array.Empty<object>()
        });
    }

    int myId = int.Parse(cp.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var rows = await db.Friendships
        .Where(f => f.RequesterId == myId || f.AddresseeId == myId)
        .ToListAsync();
    var otherIds = rows.Select(f => f.RequesterId == myId ? f.AddresseeId : f.RequesterId).Distinct().ToList();
    var users = await db.Users.Where(u => otherIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id);

    return Results.Ok(new
    {
        friends = rows.Where(r => r.Status == FriendshipStatus.Accepted).Select(r =>
        {
            var oid = r.RequesterId == myId ? r.AddresseeId : r.RequesterId;
            return new { friendshipId = r.Id, userId = oid, username = crypto.Decrypt(users[oid].Username), online = gm.IsOnline(oid) };
        }),
        incoming = rows.Where(r => r.Status == FriendshipStatus.Pending && r.AddresseeId == myId).Select(r =>
            new { friendshipId = r.Id, userId = r.RequesterId, username = crypto.Decrypt(users[r.RequesterId].Username) }),
        outgoing = rows.Where(r => r.Status == FriendshipStatus.Pending && r.RequesterId == myId).Select(r =>
            new { friendshipId = r.Id, userId = r.AddresseeId, username = crypto.Decrypt(users[r.AddresseeId].Username) })
    });
}).RequireAuthorization();

app.MapPost("/api/friends/request", async (FriendReq req, ClaimsPrincipal cp, AppDbContext db, GameManager gm, IPiiCryptoService crypto) =>
{
    if (IsGuestPrincipal(cp))
        return Results.Json(new { error = GuestRestrictedMessage }, statusCode: StatusCodes.Status403Forbidden);

    int myId = int.Parse(cp.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var meIsGuest = await db.Users.AsNoTracking().Where(u => u.Id == myId).Select(u => u.IsGuest).FirstOrDefaultAsync();
    if (meIsGuest)
        return Results.Json(new { error = GuestRestrictedMessage }, statusCode: StatusCodes.Status403Forbidden);

    if (!gm.CheckUserRateLimit(myId, "friend-req", 10, TimeSpan.FromMinutes(10)))
        return Results.Json(new { error = "Too many friend requests sent. Please wait a few minutes." }, statusCode: StatusCodes.Status429TooManyRequests);
    var targetStr = (req.Identifier ?? "").Trim().ToLowerInvariant();
    if (string.IsNullOrEmpty(targetStr)) return Results.BadRequest(new { error = "Enter a username or email." });

    var emailHash = crypto.ComputeEmailHash(targetStr);
    var usernameHash = crypto.ComputeUsernameHash(targetStr);
    var target = await db.Users.FirstOrDefaultAsync(u => u.EmailHash == emailHash || u.UsernameHash == usernameHash);
    if (target == null || target.IsGuest) return Results.NotFound(new { error = "Player not found." });
    if (target.Id == myId) return Results.BadRequest(new { error = "Cannot add yourself." });

    bool exists = await db.Friendships.AnyAsync(f =>
        (f.RequesterId == myId && f.AddresseeId == target.Id) ||
        (f.RequesterId == target.Id && f.AddresseeId == myId));
    if (exists) return Results.Conflict(new { error = "Friendship or request already exists." });

    var f = new Friendship { RequesterId = myId, AddresseeId = target.Id };
    db.Friendships.Add(f);
    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException)
    {
        return Results.Conflict(new { error = "Friendship or request already exists." });
    }
    await gm.NotifyUserAsync(target.Id, "FriendsUpdated", new { });
    return Results.Ok(new { message = "Friend request sent." });
}).RequireAuthorization().RequireRateLimiting("friend-request");

app.MapPost("/api/friends/{id:int}/accept", async (int id, ClaimsPrincipal cp, AppDbContext db, GameManager gm) =>
{
    if (IsGuestPrincipal(cp))
        return Results.Json(new { error = GuestRestrictedMessage }, statusCode: StatusCodes.Status403Forbidden);

    int myId = int.Parse(cp.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var f = await db.Friendships.FirstOrDefaultAsync(x => x.Id == id && x.AddresseeId == myId && x.Status == FriendshipStatus.Pending);
    if (f == null) return Results.NotFound();
    f.Status = FriendshipStatus.Accepted;
    await db.SaveChangesAsync();
    await gm.NotifyUserAsync(f.RequesterId, "FriendsUpdated", new { });
    return Results.Ok();
}).RequireAuthorization();

app.MapDelete("/api/friends/{id:int}", async (int id, ClaimsPrincipal cp, AppDbContext db, GameManager gm) =>
{
    if (IsGuestPrincipal(cp))
        return Results.Json(new { error = GuestRestrictedMessage }, statusCode: StatusCodes.Status403Forbidden);

    int myId = int.Parse(cp.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var f = await db.Friendships.FirstOrDefaultAsync(x => x.Id == id && (x.RequesterId == myId || x.AddresseeId == myId));
    if (f == null) return Results.NotFound();
    int other = f.RequesterId == myId ? f.AddresseeId : f.RequesterId;
    db.Friendships.Remove(f);
    await db.SaveChangesAsync();
    await gm.NotifyUserAsync(other, "FriendsUpdated", new { });
    return Results.Ok();
}).RequireAuthorization();

app.MapGet("/api/profile", async (ClaimsPrincipal cp, AppDbContext db, IPiiCryptoService crypto) =>
{
    int myId = int.Parse(cp.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var me = await db.Users.FindAsync(myId);
    if (me == null) return Results.Unauthorized();

    var recentRows = await db.UserMatchEntries
        .Where(e => e.UserId == myId)
        .OrderByDescending(e => e.FinishedAtUtc)
        .Take(15)
        .ToListAsync();

    return Results.Ok(new
    {
        stats = new
        {
            me.Wins,
            me.GamesPlayed,
            me.CurrentWinStreak,
            me.BestWinStreak,
            me.TotalVpEarned,
            me.TotalSettlementsBuilt,
            me.TotalCitiesBuilt,
            me.TotalRoadsBuilt,
            me.TotalKnightsPlayed,
            me.LongestRoadAwards,
            me.LargestArmyAwards,
            MemberSinceUtc = me.CreatedAtUtc
        },
        recentMatches = recentRows.Select(m => new
        {
            m.Id,
            m.GameId,
            m.Won,
            m.Placement,
            m.VictoryPoints,
            WinnerName = crypto.Decrypt(m.WinnerName),
            m.PlayerCount,
            m.TurnCount,
            m.SettlementsBuilt,
            m.CitiesBuilt,
            m.RoadsBuilt,
            m.KnightsPlayed,
            m.HadLongestRoad,
            m.HadLargestArmy,
            m.FinishedAtUtc
        })
    });
}).RequireAuthorization();

app.MapGet("/api/lobbies", (GameManager gm) => gm.GetPublicLobbies()).RequireAuthorization();

app.MapHub<GameHub>("/hubs/game").RequireCors(CorsPolicyName);
app.Run();

static string NormalizePostgresConnectionString(string raw)
{
    raw = raw.Trim().Trim('"', '\'');
    if (!raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
        !raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        return raw;

    var uri = new Uri(raw);
    var userInfo = uri.UserInfo.Split(':', 2);
    var csb = new NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.Port > 0 ? uri.Port : 5432,
        Database = uri.AbsolutePath.TrimStart('/'),
        Username = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : "",
        Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : ""
    };

    var query = uri.Query.TrimStart('?');
    if (!string.IsNullOrEmpty(query))
    {
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = pair.Split('=', 2);
            if (kv.Length == 2 &&
                kv[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase) &&
                Enum.TryParse<SslMode>(Uri.UnescapeDataString(kv[1]).Replace("-", ""), ignoreCase: true, out var sslMode))
            {
                csb.SslMode = sslMode;
            }
        }
    }

    return csb.ConnectionString;
}

record RegisterReq(string Email, string Username, string Password);
record ResendReq(string Email);
record VerifyReq(string Email, string Code);
record LoginReq(string Identifier, string Password);
record ForgotPasswordReq(string Identifier);
record ResetPasswordReq(string Identifier, string Code, string NewPassword);
record ChangeUsernameReq(string NewUsername);
record ChangePasswordConfirmReq(string Code, string NewPassword, string ConfirmPassword);
record FriendReq(string Identifier);
