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
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

const string AuthCookieName = "hexsettlers_auth";
const string CorsPolicyName = "FrontendCors";

var builder = WebApplication.CreateBuilder(args);

// Serialize enums as readable strings across REST & SignalR
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR().AddJsonProtocol(o =>
    o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// --- DATABASE (SQLite in dev / PostgreSQL in production) ---
var rawConn = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(rawConn))
    rawConn = Environment.GetEnvironmentVariable("DATABASE_URL") ?? "";
if (string.IsNullOrWhiteSpace(rawConn))
{
    if (builder.Environment.IsDevelopment())
        rawConn = "Data Source=hexsettlers.db";
    else
        throw new InvalidOperationException("ConnectionStrings:Default (or DATABASE_URL) must be configured in production.");
}

var dbProvider = (builder.Configuration["Database:Provider"] ?? "").Trim();
bool usePostgres =
    dbProvider.Equals("Postgres", StringComparison.OrdinalIgnoreCase) ||
    dbProvider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase) ||
    rawConn.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
    rawConn.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase) ||
    rawConn.StartsWith("Host=", StringComparison.OrdinalIgnoreCase) ||
    rawConn.StartsWith("Server=", StringComparison.OrdinalIgnoreCase);

builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (usePostgres)
        o.UseNpgsql(NormalizePostgresConnectionString(rawConn));
    else
        o.UseSqlite(rawConn);
});

builder.Services.AddHttpClient();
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

bool hasResend = !string.IsNullOrWhiteSpace(builder.Configuration["Resend:ApiKey"]) ||
                 !string.IsNullOrWhiteSpace(builder.Configuration["RESEND_API_KEY"]);
bool hasSmtp = !string.IsNullOrWhiteSpace(builder.Configuration["Smtp:Host"]);
if (!builder.Environment.IsDevelopment() && !hasResend && !hasSmtp)
    throw new InvalidOperationException("Configure Resend__ApiKey (or Smtp__Host) in production so verification emails can be sent.");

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
});

// --- COOKIE-BASED JWT AUTH ---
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
                if (ctx.Request.Cookies.TryGetValue(AuthCookieName, out var cookieToken) &&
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
            }
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();
corsLogger = app.Logger;

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.GetMigrations().Any())
        db.Database.Migrate();
    else
        db.Database.EnsureCreated();

    if (db.Database.IsSqlite())
    {
        try
        {
            db.Database.ExecuteSqlRaw("ALTER TABLE \"MatchRecords\" DROP COLUMN \"WasTwoPlayerVariant\";");
        }
        catch { /* Column already removed on fresh or upgraded databases */ }
    }
}

app.Logger.LogInformation("CORS policy '{Policy}' configured for {Count} origin(s): {Origins}",
    CorsPolicyName, allowedOrigins.Length, string.Join(", ", allowedOrigins));

app.UseForwardedHeaders();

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
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

string HashOtp(string code) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));

string CreateJwt(User user)
{
    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Username),
        new Claim(ClaimTypes.Email, user.Email)
    };
    var hours = builder.Configuration.GetValue<int>("Jwt:ExpiryHours", 168);
    var token = new JwtSecurityToken(
        issuer: builder.Configuration["Jwt:Issuer"],
        audience: builder.Configuration["Jwt:Audience"],
        claims: claims,
        expires: DateTime.UtcNow.AddHours(hours),
        signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));
    return new JwtSecurityTokenHandler().WriteToken(token);
}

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

void SetAuthCookie(HttpContext httpCtx, User user)
{
    var hours = builder.Configuration.GetValue<int>("Jwt:ExpiryHours", 168);
    httpCtx.Response.Cookies.Append(AuthCookieName, CreateJwt(user), BuildAuthCookieOptions(httpCtx, TimeSpan.FromHours(hours)));
}

// --- HEALTH ENDPOINT ---
app.MapGet("/health", async (AppDbContext db, CancellationToken ct) =>
{
    bool ok = await db.Database.CanConnectAsync(ct);
    return ok
        ? Results.Ok(new { status = "healthy", database = "ok", utc = DateTime.UtcNow })
        : Results.Json(new { status = "unhealthy", database = "unreachable" }, statusCode: StatusCodes.Status503ServiceUnavailable);
});

// --- AUTH ENDPOINTS ---
app.MapPost("/api/auth/register", async (RegisterReq req, AppDbContext db, IEmailService mail) =>
{
    var email = (req.Email ?? "").Trim().ToLowerInvariant();
    var username = (req.Username ?? "").Trim();
    var password = req.Password ?? "";
    if (!email.Contains('@') || username.Length < 3 || username.Length > 24 || password.Length < 8)
        return Results.BadRequest(new { error = "Provide valid email, username (3-24 chars), and password (8+ chars)." });

    var now = DateTime.UtcNow;
    var stalePendings = await db.PendingRegistrations
        .Where(p => p.ExpiresAtUtc < now && (p.Email == email || p.Username.ToLower() == username.ToLower()))
        .ToListAsync();
    if (stalePendings.Count > 0)
    {
        db.PendingRegistrations.RemoveRange(stalePendings);
        await db.SaveChangesAsync();
    }

    if (await db.Users.AnyAsync(u => u.Email == email))
        return Results.Conflict(new { error = "Email already registered." });
    if (await db.Users.AnyAsync(u => u.Username.ToLower() == username.ToLower()))
        return Results.Conflict(new { error = "Username already taken." });
    if (await db.PendingRegistrations.AnyAsync(p => p.Email != email && p.Username.ToLower() == username.ToLower()))
        return Results.Conflict(new { error = "Username already taken." });

    var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    var pending = await db.PendingRegistrations.FirstOrDefaultAsync(p => p.Email == email);
    if (pending != null && (now - pending.LastSentAtUtc).TotalSeconds < 60)
        return Results.BadRequest(new { error = "Please wait 60 seconds before requesting another code." });

    bool isNewPending = pending == null;
    var prevLastSent = pending != null
        ? DateTime.SpecifyKind(pending.LastSentAtUtc, DateTimeKind.Utc)
        : DateTime.UnixEpoch;
    if (pending == null)
    {
        pending = new PendingRegistration { Email = email };
        db.PendingRegistrations.Add(pending);
    }
    pending.Username = username;
    pending.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
    pending.CodeHash = HashOtp(code);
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
        app.Logger.LogError(ex, "Failed to deliver verification email to {Email}", email);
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
            app.Logger.LogWarning(rollbackEx, "Failed to roll back pending registration timestamp for {Email}", email);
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

app.MapPost("/api/auth/resend", async (ResendReq req, AppDbContext db, IEmailService mail) =>
{
    var email = (req.Email ?? "").Trim().ToLowerInvariant();
    var pending = await db.PendingRegistrations.FirstOrDefaultAsync(p => p.Email == email);
    if (pending == null) return Results.NotFound(new { error = "No pending registration for this email." });
    if ((DateTime.UtcNow - pending.LastSentAtUtc).TotalSeconds < 60)
        return Results.BadRequest(new { error = "Wait 60 seconds before resending." });

    var prevLastSent = DateTime.SpecifyKind(pending.LastSentAtUtc, DateTimeKind.Utc);
    var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    pending.CodeHash = HashOtp(code);
    pending.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10);
    pending.Attempts = 0;
    pending.LastSentAtUtc = DateTime.UtcNow;
    await db.SaveChangesAsync();
    try
    {
        await mail.SendVerificationCodeAsync(email, pending.Username, code);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Failed to deliver verification email to {Email}", email);
        try
        {
            pending.LastSentAtUtc = prevLastSent;
            await db.SaveChangesAsync();
        }
        catch (Exception rollbackEx)
        {
            app.Logger.LogWarning(rollbackEx, "Failed to roll back resend timestamp for {Email}", email);
        }
        return Results.Json(
            new { error = "Could not send verification email. Verify your email address or server email settings." },
            statusCode: StatusCodes.Status502BadGateway);
    }
    return Results.Ok(new { message = "New verification code sent." });
}).RequireRateLimiting("auth-otp");

app.MapPost("/api/auth/verify", async (VerifyReq req, HttpContext httpCtx, AppDbContext db) =>
{
    var email = (req.Email ?? "").Trim().ToLowerInvariant();
    var pending = await db.PendingRegistrations.FirstOrDefaultAsync(p => p.Email == email);
    if (pending == null) return Results.NotFound(new { error = "No pending registration found." });
    if (pending.ExpiresAtUtc < DateTime.UtcNow)
    {
        db.PendingRegistrations.Remove(pending);
        await db.SaveChangesAsync();
        return Results.BadRequest(new { error = "Code expired. Please register again." });
    }
    if (pending.Attempts >= 5)
        return Results.BadRequest(new { error = "Too many invalid attempts. Resend a new code." });

    var inputHash = Encoding.UTF8.GetBytes(HashOtp((req.Code ?? "").Trim()));
    var storedHash = Encoding.UTF8.GetBytes(pending.CodeHash);
    if (!CryptographicOperations.FixedTimeEquals(inputHash, storedHash))
    {
        pending.Attempts++;
        await db.SaveChangesAsync();
        return Results.BadRequest(new { error = $"Invalid code. {5 - pending.Attempts} attempts remaining." });
    }

    if (await db.Users.AnyAsync(u => u.Email == pending.Email || u.Username.ToLower() == pending.Username.ToLower()))
    {
        db.PendingRegistrations.Remove(pending);
        await db.SaveChangesAsync();
        return Results.Conflict(new { error = "Email or username already registered." });
    }

    // Account enters Users table ONLY after verified code
    var user = new User
    {
        Email = pending.Email,
        Username = pending.Username,
        PasswordHash = pending.PasswordHash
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

    SetAuthCookie(httpCtx, user);
    return Results.Ok(new
    {
        user = new { user.Id, user.Username, user.Email, user.Wins, user.GamesPlayed }
    });
}).RequireRateLimiting("auth-attempt");

app.MapPost("/api/auth/login", async (LoginReq req, HttpContext httpCtx, AppDbContext db) =>
{
    var identifier = (req.Identifier ?? "").Trim().ToLowerInvariant();
    if (string.IsNullOrEmpty(identifier) || string.IsNullOrEmpty(req.Password))
        return Results.Json(
            new { error = "Invalid username, email, or password." },
            statusCode: StatusCodes.Status401Unauthorized);
    var user = await db.Users.FirstOrDefaultAsync(u =>
        u.Email == identifier || u.Username.ToLower() == identifier);
    if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
        return Results.Json(
            new { error = "Invalid username, email, or password." },
            statusCode: StatusCodes.Status401Unauthorized);

    SetAuthCookie(httpCtx, user);
    return Results.Ok(new
    {
        user = new { user.Id, user.Username, user.Email, user.Wins, user.GamesPlayed }
    });
}).RequireRateLimiting("auth-attempt");

app.MapPost("/api/auth/logout", (HttpContext httpCtx) =>
{
    httpCtx.Response.Cookies.Delete(AuthCookieName, BuildAuthCookieOptions(httpCtx, null));
    return Results.Ok(new { ok = true });
});

app.MapGet("/api/auth/me", async (ClaimsPrincipal cp, HttpContext httpCtx, AppDbContext db) =>
{
    int id = int.Parse(cp.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var user = await db.Users.FindAsync(id);
    if (user == null)
    {
        httpCtx.Response.Cookies.Delete(AuthCookieName, BuildAuthCookieOptions(httpCtx, null));
        return Results.Json(new { error = "Session is no longer valid." }, statusCode: StatusCodes.Status401Unauthorized);
    }
    return Results.Ok(new { user.Id, user.Username, user.Email, user.Wins, user.GamesPlayed });
}).RequireAuthorization();

// --- FRIENDS ENDPOINTS ---
app.MapGet("/api/friends", async (ClaimsPrincipal cp, AppDbContext db, GameManager gm) =>
{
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
            return new { friendshipId = r.Id, userId = oid, username = users[oid].Username, online = gm.IsOnline(oid) };
        }),
        incoming = rows.Where(r => r.Status == FriendshipStatus.Pending && r.AddresseeId == myId).Select(r =>
            new { friendshipId = r.Id, userId = r.RequesterId, username = users[r.RequesterId].Username }),
        outgoing = rows.Where(r => r.Status == FriendshipStatus.Pending && r.RequesterId == myId).Select(r =>
            new { friendshipId = r.Id, userId = r.AddresseeId, username = users[r.AddresseeId].Username })
    });
}).RequireAuthorization();

app.MapPost("/api/friends/request", async (FriendReq req, ClaimsPrincipal cp, AppDbContext db, GameManager gm) =>
{
    int myId = int.Parse(cp.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var targetStr = req.Identifier.Trim().ToLowerInvariant();
    var target = await db.Users.FirstOrDefaultAsync(u => u.Email == targetStr || u.Username.ToLower() == targetStr);
    if (target == null) return Results.NotFound(new { error = "Player not found." });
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
}).RequireAuthorization();

app.MapPost("/api/friends/{id:int}/accept", async (int id, ClaimsPrincipal cp, AppDbContext db, GameManager gm) =>
{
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
    int myId = int.Parse(cp.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var f = await db.Friendships.FirstOrDefaultAsync(x => x.Id == id && (x.RequesterId == myId || x.AddresseeId == myId));
    if (f == null) return Results.NotFound();
    int other = f.RequesterId == myId ? f.AddresseeId : f.RequesterId;
    db.Friendships.Remove(f);
    await db.SaveChangesAsync();
    await gm.NotifyUserAsync(other, "FriendsUpdated", new { });
    return Results.Ok();
}).RequireAuthorization();

app.MapGet("/api/matches", async (AppDbContext db) =>
    await db.MatchRecords.OrderByDescending(m => m.FinishedAtUtc).Take(20).ToListAsync()).RequireAuthorization();

app.MapGet("/api/lobbies", (GameManager gm) => gm.GetPublicLobbies()).RequireAuthorization();

app.MapHub<GameHub>("/hubs/game").RequireCors(CorsPolicyName);
app.Run();

static string NormalizePostgresConnectionString(string raw)
{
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
record FriendReq(string Identifier);
