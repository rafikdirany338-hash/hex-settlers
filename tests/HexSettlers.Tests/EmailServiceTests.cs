using System.Net;
using System.Text;
using System.Text.Json;
using HexSettlers.Api.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

namespace HexSettlers.Tests;

public class EmailServiceTests
{
    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => handler(request, cancellationToken);
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class StubHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "HexSettlers.Api";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, formatter(state, exception)));
    }

    private static IConfiguration BuildConfig(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    [Fact]
    public async Task SendVerificationCode_WithResendApiKey_PostsExpectedRequestAndNeverLogsCode()
    {
        HttpMethod? capturedMethod = null;
        Uri? capturedUri = null;
        string? capturedAuthScheme = null;
        string? capturedAuthParam = null;
        string? capturedBody = null;

        var handler = new StubHttpMessageHandler(async (req, ct) =>
        {
            capturedMethod = req.Method;
            capturedUri = req.RequestUri;
            capturedAuthScheme = req.Headers.Authorization?.Scheme;
            capturedAuthParam = req.Headers.Authorization?.Parameter;
            capturedBody = await req.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"id\":\"msg_123\"}", Encoding.UTF8, "application/json")
            };
        });

        var config = BuildConfig(new()
        {
            ["Resend:ApiKey"] = "re_test_secret_key",
            ["Resend:FromEmail"] = "verify@example.com",
            ["Resend:FromName"] = "HexSettlers"
        });
        var logger = new CapturingLogger<EmailService>();
        var svc = new EmailService(
            new StubHttpClientFactory(handler),
            config,
            new StubHostEnvironment(Environments.Production),
            logger);

        const string otp = "482913";
        await svc.SendVerificationCodeAsync("player@example.com", "Alice", otp);

        Assert.Equal(HttpMethod.Post, capturedMethod);
        Assert.Equal("https://api.resend.com/emails", capturedUri?.ToString());
        Assert.Equal("Bearer", capturedAuthScheme);
        Assert.Equal("re_test_secret_key", capturedAuthParam);
        Assert.NotNull(capturedBody);

        using var doc = JsonDocument.Parse(capturedBody!);
        var root = doc.RootElement;
        Assert.Equal("HexSettlers <verify@example.com>", root.GetProperty("from").GetString());
        Assert.Equal("player@example.com", root.GetProperty("to")[0].GetString());
        Assert.Contains(otp, root.GetProperty("subject").GetString());
        Assert.Contains(otp, root.GetProperty("text").GetString());

        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains(otp, StringComparison.Ordinal));
        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains("re_test_secret_key", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SendVerificationCode_WhenResendReturns403_ThrowsWithoutLoggingOtpOrApiKey()
    {
        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.Forbidden)
            {
                Content = new StringContent("{\"message\":\"Domain not verified\"}", Encoding.UTF8, "application/json")
            }));

        const string secretKey = "re_secret_forbidden_key";
        const string otp = "739204";
        var config = BuildConfig(new()
        {
            ["Resend:ApiKey"] = secretKey
        });
        var logger = new CapturingLogger<EmailService>();
        var svc = new EmailService(
            new StubHttpClientFactory(handler),
            config,
            new StubHostEnvironment(Environments.Production),
            logger);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.SendVerificationCodeAsync("player@example.com", "Bob", otp));

        Assert.Contains("403", ex.Message);
        Assert.DoesNotContain(otp, ex.Message);
        Assert.DoesNotContain(secretKey, ex.Message);
        Assert.Contains(logger.Entries, e => e.Level == LogLevel.Error && e.Message.Contains("403"));
        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains(otp, StringComparison.Ordinal));
        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains(secretKey, StringComparison.Ordinal));
    }

    [Fact]
    public async Task SendVerificationCode_NoProvider_ThrowsInProductionAndLogsDevOnlyInDevelopment()
    {
        var emptyConfig = BuildConfig([]);
        var factory = new StubHttpClientFactory(new StubHttpMessageHandler((_, _) =>
            throw new InvalidOperationException("HTTP should not be called.")));

        var prodLogger = new CapturingLogger<EmailService>();
        var prodSvc = new EmailService(factory, emptyConfig, new StubHostEnvironment(Environments.Production), prodLogger);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            prodSvc.SendVerificationCodeAsync("player@example.com", "Carol", "555111"));
        Assert.DoesNotContain(prodLogger.Entries, e => e.Message.Contains("[DEV EMAIL]", StringComparison.Ordinal));
        Assert.DoesNotContain(prodLogger.Entries, e => e.Message.Contains("555111", StringComparison.Ordinal));

        var devLogger = new CapturingLogger<EmailService>();
        var devSvc = new EmailService(factory, emptyConfig, new StubHostEnvironment(Environments.Development), devLogger);
        await devSvc.SendVerificationCodeAsync("player@example.com", "Carol", "555111");
        Assert.Contains(devLogger.Entries, e => e.Message.Contains("[DEV EMAIL]", StringComparison.Ordinal) && e.Message.Contains("555111", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SendPasswordResetCode_WithResendApiKey_PostsResetEmailAndNeverLogsCodeOrKey()
    {
        string? capturedBody = null;
        string? capturedAuthParam = null;

        var handler = new StubHttpMessageHandler(async (req, ct) =>
        {
            capturedAuthParam = req.Headers.Authorization?.Parameter;
            capturedBody = await req.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"id\":\"msg_reset_1\"}", Encoding.UTF8, "application/json")
            };
        });

        const string secretKey = "re_reset_secret_key";
        const string otp = "914275";
        var config = BuildConfig(new()
        {
            ["Resend:ApiKey"] = secretKey,
            ["Resend:FromEmail"] = "verify@example.com",
            ["Resend:FromName"] = "HexSettlers"
        });
        var logger = new CapturingLogger<EmailService>();
        var svc = new EmailService(
            new StubHttpClientFactory(handler),
            config,
            new StubHostEnvironment(Environments.Production),
            logger);

        await svc.SendPasswordResetCodeAsync("player@example.com", "Dana", otp);

        Assert.Equal(secretKey, capturedAuthParam);
        Assert.NotNull(capturedBody);
        using var doc = JsonDocument.Parse(capturedBody!);
        var root = doc.RootElement;
        Assert.Contains("password reset", root.GetProperty("subject").GetString(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains(otp, root.GetProperty("subject").GetString());
        Assert.Contains(otp, root.GetProperty("text").GetString());
        Assert.Contains("remains unchanged", root.GetProperty("text").GetString(), StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains(otp, StringComparison.Ordinal));
        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains(secretKey, StringComparison.Ordinal));
        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains("player@example.com", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task SendVerificationCode_WithBrevoApiKey_PostsExpectedRequestAndNeverLogsCodeOrKey()
    {
        HttpMethod? capturedMethod = null;
        Uri? capturedUri = null;
        string? capturedApiKey = null;
        string? capturedBody = null;

        var handler = new StubHttpMessageHandler(async (req, ct) =>
        {
            capturedMethod = req.Method;
            capturedUri = req.RequestUri;
            capturedApiKey = req.Headers.TryGetValues("api-key", out var vals) ? vals.FirstOrDefault() : null;
            capturedBody = await req.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent("{\"messageId\":\"<brevo_123>\"}", Encoding.UTF8, "application/json")
            };
        });

        const string secretKey = "xkeysib-test-secret";
        const string otp = "603819";
        var config = BuildConfig(new()
        {
            ["Brevo:ApiKey"] = secretKey,
            ["Brevo:FromEmail"] = "sender@gmail.com",
            ["Brevo:FromName"] = "HexSettlers",
            ["Resend:ApiKey"] = "re_should_not_be_used"
        });
        var logger = new CapturingLogger<EmailService>();
        var svc = new EmailService(
            new StubHttpClientFactory(handler),
            config,
            new StubHostEnvironment(Environments.Production),
            logger);

        await svc.SendVerificationCodeAsync("friend@gmail.com", "Jad", otp);

        Assert.Equal(HttpMethod.Post, capturedMethod);
        Assert.Equal("https://api.brevo.com/v3/smtp/email", capturedUri?.ToString());
        Assert.Equal(secretKey, capturedApiKey);
        Assert.NotNull(capturedBody);

        using var doc = JsonDocument.Parse(capturedBody!);
        var root = doc.RootElement;
        Assert.Equal("sender@gmail.com", root.GetProperty("sender").GetProperty("email").GetString());
        Assert.Equal("friend@gmail.com", root.GetProperty("to")[0].GetProperty("email").GetString());
        Assert.Contains(otp, root.GetProperty("subject").GetString());
        Assert.Contains(otp, root.GetProperty("textContent").GetString());

        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains(otp, StringComparison.Ordinal));
        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains(secretKey, StringComparison.Ordinal));
        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains("friend@gmail.com", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task SendVerificationCode_WithEmailWebhook_TakesPriorityAndNeverLogsSecretOrOtp()
    {
        HttpMethod? capturedMethod = null;
        Uri? capturedUri = null;
        string? capturedBody = null;

        var handler = new StubHttpMessageHandler(async (req, ct) =>
        {
            capturedMethod = req.Method;
            capturedUri = req.RequestUri;
            capturedBody = await req.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"ok\":true}", Encoding.UTF8, "application/json")
            };
        });

        const string secret = "wh_secret_987654";
        const string otp = "314159";
        var config = BuildConfig(new()
        {
            ["EmailWebhook:Url"] = "https://script.google.com/macros/s/test-id/exec",
            ["EmailWebhook:Secret"] = secret,
            ["EmailWebhook:FromName"] = "HexSettlers",
            ["Resend:ApiKey"] = "re_ignored"
        });
        var logger = new CapturingLogger<EmailService>();
        var svc = new EmailService(
            new StubHttpClientFactory(handler),
            config,
            new StubHostEnvironment(Environments.Production),
            logger);

        await svc.SendVerificationCodeAsync("friend@gmail.com", "Jad", otp);

        Assert.Equal(HttpMethod.Post, capturedMethod);
        Assert.Equal("https://script.google.com/macros/s/test-id/exec", capturedUri?.ToString());
        Assert.NotNull(capturedBody);

        using var doc = JsonDocument.Parse(capturedBody!);
        var root = doc.RootElement;
        Assert.Equal(secret, root.GetProperty("secret").GetString());
        Assert.Equal("friend@gmail.com", root.GetProperty("to").GetString());
        Assert.Contains(otp, root.GetProperty("subject").GetString());
        Assert.Contains(otp, root.GetProperty("text").GetString());
        Assert.Contains(otp, root.GetProperty("html").GetString());

        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains(otp, StringComparison.Ordinal));
        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains(secret, StringComparison.Ordinal));
        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains("friend@gmail.com", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task SendPasswordResetCode_WhenEmailWebhookReturnsOkFalse_ThrowsWithoutLeakingSecretOrOtp()
    {
        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"ok\":false,\"error\":\"Unauthorized\"}", Encoding.UTF8, "application/json")
            }));

        const string secret = "wh_secret_fail";
        const string otp = "271828";
        var config = BuildConfig(new()
        {
            ["EmailWebhook:Url"] = "https://script.google.com/macros/s/test-id/exec",
            ["EmailWebhook:Secret"] = secret
        });
        var logger = new CapturingLogger<EmailService>();
        var svc = new EmailService(
            new StubHttpClientFactory(handler),
            config,
            new StubHostEnvironment(Environments.Production),
            logger);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.SendPasswordResetCodeAsync("friend@gmail.com", "Jad", otp));

        Assert.Contains("Unauthorized", ex.Message);
        Assert.DoesNotContain(secret, ex.Message);
        Assert.DoesNotContain(otp, ex.Message);
        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains(secret, StringComparison.Ordinal));
        Assert.DoesNotContain(logger.Entries, e => e.Message.Contains(otp, StringComparison.Ordinal));
    }
}
