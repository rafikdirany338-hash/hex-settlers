using HexSettlers.Api.Services;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HexSettlers.Tests;

public class CorsOriginTests
{
    private sealed class CapturingResponseFeature : IHttpResponseFeature
    {
        private readonly List<(Func<object, Task> Callback, object State)> _onStarting = [];
        public int StatusCode { get; set; } = StatusCodes.Status200OK;
        public string? ReasonPhrase { get; set; }
        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
        public Stream Body { get; set; } = new MemoryStream();
        public bool HasStarted { get; private set; }
        public void OnStarting(Func<object, Task> callback, object state) => _onStarting.Add((callback, state));
        public void OnCompleted(Func<object, Task> callback, object state) { }
        public async Task FireOnStartingAsync()
        {
            HasStarted = true;
            for (int i = _onStarting.Count - 1; i >= 0; i--)
                await _onStarting[i].Callback(_onStarting[i].State);
        }
    }

    private static IConfiguration BuildConfig(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static (CorsMiddleware Middleware, IServiceProvider Services) BuildCorsMiddleware(
        string policyName, string[] allowedOrigins, RequestDelegate next)
    {
        var originSet = new HashSet<string>(allowedOrigins, StringComparer.OrdinalIgnoreCase);
        var services = new ServiceCollection()
            .AddLogging()
            .AddCors(o =>
            {
                o.DefaultPolicyName = policyName;
                o.AddPolicy(policyName, p => p
                    .SetIsOriginAllowed(origin => CorsOriginHelper.IsOriginAllowed(origin, originSet))
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials());
            })
            .BuildServiceProvider();

        var middleware = new CorsMiddleware(
            next,
            services.GetRequiredService<ICorsService>(),
            NullLoggerFactory.Instance,
            policyName);

        return (middleware, services);
    }

    [Fact]
    public void ResolveAllowedOrigins_BindsIndexedArray_TrimsAndDeduplicatesCaseInsensitively()
    {
        var config = BuildConfig(new()
        {
            ["AllowedOrigins:0"] = "  https://hexsettlers.netlify.app/  ",
            ["AllowedOrigins:1"] = "HTTPS://HEXSETTLERS.NETLIFY.APP",
            ["AllowedOrigins:2"] = "https://preview.example.com///"
        });

        var origins = CorsOriginHelper.ResolveAllowedOrigins(config, isDevelopment: false);

        Assert.Equal(2, origins.Length);
        Assert.Equal("https://hexsettlers.netlify.app", origins[0]);
        Assert.Equal("https://preview.example.com", origins[1]);
    }

    [Fact]
    public void ResolveAllowedOrigins_HandlesScalarCommaSeparatedAndEnvFallback()
    {
        var scalarConfig = BuildConfig(new()
        {
            ["AllowedOrigins"] = "https://hexsettlers.netlify.app/, https://alt.example.com"
        });
        var scalar = CorsOriginHelper.ResolveAllowedOrigins(scalarConfig, isDevelopment: false);
        Assert.Equal(["https://hexsettlers.netlify.app", "https://alt.example.com"], scalar);

        var envConfig = BuildConfig(new()
        {
            ["ALLOWED_ORIGINS"] = "https://hexsettlers.netlify.app; https://other.example.com/"
        });
        var fromEnv = CorsOriginHelper.ResolveAllowedOrigins(envConfig, isDevelopment: false);
        Assert.Equal(["https://hexsettlers.netlify.app", "https://other.example.com"], fromEnv);
    }

    [Fact]
    public void ResolveAllowedOrigins_NormalizesQuotedJsonArrayPathSuffixedAndSingleUnderscoreKeys()
    {
        var quoted = BuildConfig(new()
        {
            ["AllowedOrigins:0"] = "\"https://hexsettlers.netlify.app/\""
        });
        Assert.Equal(["https://hexsettlers.netlify.app"], CorsOriginHelper.ResolveAllowedOrigins(quoted, isDevelopment: false));

        var jsonArray = BuildConfig(new()
        {
            ["AllowedOrigins"] = "[\"https://hexsettlers.netlify.app/login\"]"
        });
        Assert.Equal(["https://hexsettlers.netlify.app"], CorsOriginHelper.ResolveAllowedOrigins(jsonArray, isDevelopment: false));

        var singleUnderscore = BuildConfig(new()
        {
            ["AllowedOrigins_0"] = "https://hexsettlers.netlify.app"
        });
        Assert.Equal(["https://hexsettlers.netlify.app"], CorsOriginHelper.ResolveAllowedOrigins(singleUnderscore, isDevelopment: false));
    }

    [Fact]
    public void ResolveAllowedOrigins_RejectsWildcardsAndProductionLocalhostOrEmpty_DefaultsInDev()
    {
        var wildcard = BuildConfig(new() { ["AllowedOrigins:0"] = "*" });
        Assert.Throws<InvalidOperationException>(() => CorsOriginHelper.ResolveAllowedOrigins(wildcard, isDevelopment: false));

        var subWildcard = BuildConfig(new() { ["AllowedOrigins:0"] = "https://*.netlify.app" });
        Assert.Throws<InvalidOperationException>(() => CorsOriginHelper.ResolveAllowedOrigins(subWildcard, isDevelopment: false));

        var prodEmpty = BuildConfig([]);
        Assert.Throws<InvalidOperationException>(() => CorsOriginHelper.ResolveAllowedOrigins(prodEmpty, isDevelopment: false));

        var prodLocalhost = BuildConfig(new() { ["AllowedOrigins:0"] = "http://localhost:5173" });
        Assert.Throws<InvalidOperationException>(() => CorsOriginHelper.ResolveAllowedOrigins(prodLocalhost, isDevelopment: false));

        var devEmpty = BuildConfig([]);
        var devOrigins = CorsOriginHelper.ResolveAllowedOrigins(devEmpty, isDevelopment: true);
        Assert.Equal(["http://localhost:5173", "http://127.0.0.1:5173"], devOrigins);
    }

    [Fact]
    public void IsOriginAllowed_MatchesNormalizedVariants_AndRejectsSpoofedOrHttpOrigins()
    {
        var allowed = new HashSet<string>(["https://hexsettlers.netlify.app"], StringComparer.OrdinalIgnoreCase);

        Assert.True(CorsOriginHelper.IsOriginAllowed("https://hexsettlers.netlify.app", allowed));
        Assert.True(CorsOriginHelper.IsOriginAllowed("HTTPS://HexSettlers.Netlify.App", allowed));
        Assert.True(CorsOriginHelper.IsOriginAllowed("https://hexsettlers.netlify.app/", allowed));
        Assert.True(CorsOriginHelper.IsOriginAllowed("https://hexsettlers.netlify.app:443", allowed));

        Assert.False(CorsOriginHelper.IsOriginAllowed("https://hexsettlers.netlify.app.evil.com", allowed));
        Assert.False(CorsOriginHelper.IsOriginAllowed("http://hexsettlers.netlify.app", allowed));
        Assert.False(CorsOriginHelper.IsOriginAllowed("", allowed));
        Assert.False(CorsOriginHelper.IsOriginAllowed(null, allowed));
    }

    [Fact]
    public async Task CorsMiddleware_OptionsPreflight_Returns204WithHeadersForAllowedOrigin()
    {
        bool nextCalled = false;
        var (middleware, services) = BuildCorsMiddleware("FrontendCors", ["https://hexsettlers.netlify.app"], _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        var ctx = new DefaultHttpContext { RequestServices = services };
        ctx.Request.Method = HttpMethods.Options;
        ctx.Request.Path = "/api/auth/login";
        ctx.Request.Headers.Origin = "https://hexsettlers.netlify.app";
        ctx.Request.Headers.AccessControlRequestMethod = HttpMethods.Post;
        ctx.Request.Headers.AccessControlRequestHeaders = "content-type";

        await middleware.Invoke(ctx, services.GetRequiredService<ICorsPolicyProvider>());

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status204NoContent, ctx.Response.StatusCode);
        Assert.Equal("https://hexsettlers.netlify.app", ctx.Response.Headers.AccessControlAllowOrigin.ToString());
        Assert.Equal("true", ctx.Response.Headers.AccessControlAllowCredentials.ToString());
        Assert.Equal("POST", ctx.Response.Headers.AccessControlAllowMethods.ToString());
        Assert.Equal("content-type", ctx.Response.Headers.AccessControlAllowHeaders.ToString());
    }

    [Fact]
    public async Task CorsMiddleware_PostRequest_ReturnsCorsHeadersAndInvokesHandler()
    {
        bool nextCalled = false;
        var (middleware, services) = BuildCorsMiddleware("FrontendCors", ["https://hexsettlers.netlify.app"], c =>
        {
            nextCalled = true;
            c.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        });

        var respFeature = new CapturingResponseFeature();
        var ctx = new DefaultHttpContext { RequestServices = services };
        ctx.Features.Set<IHttpResponseFeature>(respFeature);
        ctx.Request.Method = HttpMethods.Post;
        ctx.Request.Path = "/api/auth/login";
        ctx.Request.Headers.Origin = "https://hexsettlers.netlify.app";

        await middleware.Invoke(ctx, services.GetRequiredService<ICorsPolicyProvider>());
        await respFeature.FireOnStartingAsync();

        Assert.True(nextCalled);
        Assert.Equal(StatusCodes.Status401Unauthorized, ctx.Response.StatusCode);
        Assert.Equal("https://hexsettlers.netlify.app", ctx.Response.Headers.AccessControlAllowOrigin.ToString());
        Assert.Equal("true", ctx.Response.Headers.AccessControlAllowCredentials.ToString());
        Assert.Contains("Origin", ctx.Response.Headers.Vary.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CorsMiddleware_DisallowedOriginPreflight_Returns204WithoutAllowOriginHeader()
    {
        var (middleware, services) = BuildCorsMiddleware("FrontendCors", ["https://hexsettlers.netlify.app"], _ => Task.CompletedTask);

        var ctx = new DefaultHttpContext { RequestServices = services };
        ctx.Request.Method = HttpMethods.Options;
        ctx.Request.Path = "/api/auth/login";
        ctx.Request.Headers.Origin = "https://evil.example.com";
        ctx.Request.Headers.AccessControlRequestMethod = HttpMethods.Post;

        await middleware.Invoke(ctx, services.GetRequiredService<ICorsPolicyProvider>());

        Assert.Equal(StatusCodes.Status204NoContent, ctx.Response.StatusCode);
        Assert.True(string.IsNullOrEmpty(ctx.Response.Headers.AccessControlAllowOrigin.ToString()));
    }
}
