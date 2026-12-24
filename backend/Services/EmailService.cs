using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace HexSettlers.Api.Services;

public interface IEmailService
{
    Task SendVerificationCodeAsync(string toEmail, string username, string code, CancellationToken ct = default);
    Task SendPasswordResetCodeAsync(string toEmail, string username, string code, CancellationToken ct = default);
}

public class EmailService(
    IHttpClientFactory httpClientFactory,
    IConfiguration config,
    IHostEnvironment env,
    ILogger<EmailService> logger) : IEmailService
{
    private const string ResendEndpoint = "https://api.resend.com/emails";
    private const string BrevoEndpoint = "https://api.brevo.com/v3/smtp/email";
    private static readonly TimeSpan ProviderTimeout = TimeSpan.FromSeconds(15);

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();

    private static string MaskEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return "***";
        var trimmed = email.Trim();
        var at = trimmed.IndexOf('@');
        if (at <= 0) return "***";
        var local = trimmed[..at];
        var prefix = local.Length <= 2 ? local[..1] : local[..2];
        return $"{prefix}***{trimmed[at..]}";
    }

    public Task SendVerificationCodeAsync(string toEmail, string username, string code, CancellationToken ct = default)
    {
        var subject = $"Your HexSettlers verification code: {code}";
        var plainText =
            $"Hi {username},\n\n" +
            $"Enter this 6-digit verification code to create your account:\n\n" +
            $"    {code}\n\n" +
            $"This code expires in 10 minutes.\n" +
            $"If you didn't request this, ignore this email.";

        var safeUser = WebUtility.HtmlEncode(username);
        var safeCode = WebUtility.HtmlEncode(code);
        var htmlBody =
            $"<div style=\"font-family:Georgia,serif;color:#1c1917;max-width:460px;margin:0 auto;padding:24px;background:#fbf7ef;border:1px solid #d8c8ab;border-radius:12px;\">" +
            $"<h2 style=\"margin:0 0 12px;color:#141c24;letter-spacing:0.02em;\">HexSettlers Verification</h2>" +
            $"<p style=\"margin:0 0 10px;line-height:1.5;\">Hi <strong>{safeUser}</strong>,</p>" +
            $"<p style=\"margin:0 0 14px;line-height:1.5;\">Enter this 6-digit verification code to complete your account registration:</p>" +
            $"<div style=\"font-size:30px;font-weight:bold;letter-spacing:8px;text-align:center;padding:16px;margin:16px 0;background:#ffffff;border:1px solid #d8c8ab;border-radius:8px;color:#8a5600;\">{safeCode}</div>" +
            $"<p style=\"margin:0;font-size:13px;color:#57534e;line-height:1.45;\">This code expires in 10 minutes. If you didn't request this, you can safely ignore this email.</p>" +
            $"</div>";

        return SendEmailAsync(toEmail, username, code, subject, plainText, htmlBody, "Verification", ct);
    }

    public Task SendPasswordResetCodeAsync(string toEmail, string username, string code, CancellationToken ct = default)
    {
        var subject = $"Your HexSettlers password reset code: {code}";
        var plainText =
            $"Hi {username},\n\n" +
            $"We received a request to reset your HexSettlers password.\n" +
            $"Enter this 6-digit code to choose a new password:\n\n" +
            $"    {code}\n\n" +
            $"This code expires in 10 minutes.\n" +
            $"If you didn't request a reset, your password remains unchanged and you can safely ignore this email.";

        var safeUser = WebUtility.HtmlEncode(username);
        var safeCode = WebUtility.HtmlEncode(code);
        var htmlBody =
            $"<div style=\"font-family:Georgia,serif;color:#1c1917;max-width:460px;margin:0 auto;padding:24px;background:#fbf7ef;border:1px solid #d8c8ab;border-radius:12px;\">" +
            $"<h2 style=\"margin:0 0 12px;color:#141c24;letter-spacing:0.02em;\">HexSettlers Password Reset</h2>" +
            $"<p style=\"margin:0 0 10px;line-height:1.5;\">Hi <strong>{safeUser}</strong>,</p>" +
            $"<p style=\"margin:0 0 14px;line-height:1.5;\">Enter this 6-digit code to reset your password and pick a new one:</p>" +
            $"<div style=\"font-size:30px;font-weight:bold;letter-spacing:8px;text-align:center;padding:16px;margin:16px 0;background:#ffffff;border:1px solid #d8c8ab;border-radius:8px;color:#8a5600;\">{safeCode}</div>" +
            $"<p style=\"margin:0;font-size:13px;color:#57534e;line-height:1.45;\">This code expires in 10 minutes. If you didn't request a password reset, your password remains unchanged and you can safely ignore this email.</p>" +
            $"</div>";

        return SendEmailAsync(toEmail, username, code, subject, plainText, htmlBody, "Password reset", ct);
    }

    private async Task SendEmailAsync(
        string toEmail,
        string username,
        string code,
        string subject,
        string plainText,
        string htmlBody,
        string emailKind,
        CancellationToken ct)
    {
        var webhookUrl = FirstNonEmpty(config["EmailWebhook:Url"], config["EMAIL_WEBHOOK_URL"]);
        if (webhookUrl != null)
        {
            await SendViaWebhookAsync(webhookUrl, toEmail, username, subject, plainText, htmlBody, emailKind, ct);
            return;
        }

        var brevoApiKey = FirstNonEmpty(config["Brevo:ApiKey"], config["BREVO_API_KEY"]);
        if (brevoApiKey != null)
        {
            await SendViaBrevoAsync(brevoApiKey, toEmail, username, subject, plainText, htmlBody, emailKind, ct);
            return;
        }

        var resendApiKey = FirstNonEmpty(config["Resend:ApiKey"], config["RESEND_API_KEY"]);
        if (resendApiKey != null)
        {
            await SendViaResendAsync(resendApiKey, toEmail, subject, plainText, htmlBody, emailKind, ct);
            return;
        }

        var smtpHost = FirstNonEmpty(config["Smtp:Host"]);
        if (smtpHost != null)
        {
            await SendViaSmtpAsync(smtpHost, toEmail, subject, plainText, htmlBody, emailKind, ct);
            return;
        }

        if (env.IsDevelopment())
        {
            logger.LogWarning("No EmailWebhook, Brevo, Resend, or SMTP provider configured. [DEV EMAIL] Kind={Kind} To={Email} User={User} Code={Code}",
                emailKind, toEmail, username, code);
            return;
        }

        throw new InvalidOperationException("No email provider is configured for this environment. Set EmailWebhook__Url, Brevo__ApiKey, Resend__ApiKey, or Smtp__Host.");
    }

    private async Task SendViaWebhookAsync(
        string webhookUrl,
        string toEmail,
        string toName,
        string subject,
        string plainText,
        string htmlBody,
        string emailKind,
        CancellationToken ct)
    {
        var secret = FirstNonEmpty(config["EmailWebhook:Secret"], config["EMAIL_WEBHOOK_SECRET"]) ?? "";
        var fromName = FirstNonEmpty(config["EmailWebhook:FromName"], config["Resend:FromName"], config["Smtp:FromName"], "HexSettlers")!;
        var masked = MaskEmail(toEmail);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(ProviderTimeout);

        using var http = httpClientFactory.CreateClient("EmailWebhook");
        using var req = new HttpRequestMessage(HttpMethod.Post, webhookUrl);
        req.Content = JsonContent.Create(new
        {
            secret,
            to = toEmail,
            toName,
            fromName,
            subject,
            text = plainText,
            html = htmlBody
        });

        using var resp = await http.SendAsync(req, timeoutCts.Token);
        var body = await resp.Content.ReadAsStringAsync(timeoutCts.Token);
        if (!resp.IsSuccessStatusCode)
        {
            logger.LogError("EmailWebhook failed ({Kind}) for {Email} with HTTP {StatusCode}: {Error}",
                emailKind, masked, (int)resp.StatusCode, body.Length > 300 ? body[..300] : body);
            throw new InvalidOperationException($"Email delivery via EmailWebhook failed with HTTP {(int)resp.StatusCode}.");
        }

        if (!string.IsNullOrWhiteSpace(body) && body.TrimStart().StartsWith('{'))
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("ok", out var okProp) &&
                    okProp.ValueKind == JsonValueKind.False)
                {
                    var errMsg = doc.RootElement.TryGetProperty("error", out var errProp)
                        ? errProp.GetString() ?? "Unknown webhook error"
                        : "Webhook reported failure";
                    logger.LogError("EmailWebhook rejected ({Kind}) for {Email}: {Error}", emailKind, masked, errMsg);
                    throw new InvalidOperationException($"Email delivery via EmailWebhook failed: {errMsg}");
                }
            }
            catch (JsonException)
            {
                // Ignore non-JSON success responses
            }
        }

        logger.LogInformation("{Kind} email sent via EmailWebhook to {Email}", emailKind, masked);
    }

    private async Task SendViaBrevoAsync(
        string apiKey,
        string toEmail,
        string toName,
        string subject,
        string plainText,
        string htmlBody,
        string emailKind,
        CancellationToken ct)
    {
        var fromEmail = FirstNonEmpty(
            config["Brevo:FromEmail"],
            config["BREVO_FROM_EMAIL"],
            config["Smtp:FromEmail"])
            ?? throw new InvalidOperationException("Brevo__FromEmail must be set to your verified Brevo sender email address.");
        var fromName = FirstNonEmpty(config["Brevo:FromName"], config["Smtp:FromName"], "HexSettlers")!;
        var masked = MaskEmail(toEmail);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(ProviderTimeout);

        using var http = httpClientFactory.CreateClient("Brevo");
        using var req = new HttpRequestMessage(HttpMethod.Post, BrevoEndpoint);
        req.Headers.Add("api-key", apiKey);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        req.Content = JsonContent.Create(new
        {
            sender = new { name = fromName, email = fromEmail },
            to = new[] { new { email = toEmail, name = toName } },
            subject,
            textContent = plainText,
            htmlContent = htmlBody
        });

        using var resp = await http.SendAsync(req, timeoutCts.Token);
        if (!resp.IsSuccessStatusCode)
        {
            var errBody = await resp.Content.ReadAsStringAsync(timeoutCts.Token);
            logger.LogError("Brevo email API failed ({Kind}) for {Email} with HTTP {StatusCode}: {Error}",
                emailKind, masked, (int)resp.StatusCode, errBody);
            throw new InvalidOperationException($"Email delivery via Brevo failed with HTTP {(int)resp.StatusCode}.");
        }

        logger.LogInformation("{Kind} email sent via Brevo to {Email}", emailKind, masked);
    }

    private async Task SendViaResendAsync(
        string apiKey,
        string toEmail,
        string subject,
        string plainText,
        string htmlBody,
        string emailKind,
        CancellationToken ct)
    {
        var fromEmail = FirstNonEmpty(config["Resend:FromEmail"], config["RESEND_FROM_EMAIL"], "onboarding@resend.dev")!;
        var fromName = FirstNonEmpty(config["Resend:FromName"], config["Smtp:FromName"], "HexSettlers")!;
        var fromHeader = fromEmail.Contains('<') ? fromEmail : $"{fromName} <{fromEmail}>";
        var masked = MaskEmail(toEmail);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(ProviderTimeout);

        using var http = httpClientFactory.CreateClient("Resend");
        using var req = new HttpRequestMessage(HttpMethod.Post, ResendEndpoint);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        req.Content = JsonContent.Create(new
        {
            from = fromHeader,
            to = new[] { toEmail },
            subject,
            text = plainText,
            html = htmlBody
        });

        using var resp = await http.SendAsync(req, timeoutCts.Token);
        if (!resp.IsSuccessStatusCode)
        {
            var errBody = await resp.Content.ReadAsStringAsync(timeoutCts.Token);
            logger.LogError("Resend email API failed ({Kind}) for {Email} with HTTP {StatusCode}: {Error}",
                emailKind, masked, (int)resp.StatusCode, errBody);
            throw new InvalidOperationException($"Email delivery via Resend failed with HTTP {(int)resp.StatusCode}.");
        }

        logger.LogInformation("{Kind} email sent via Resend to {Email}", emailKind, masked);
    }

    private async Task SendViaSmtpAsync(
        string host,
        string toEmail,
        string subject,
        string plainText,
        string htmlBody,
        string emailKind,
        CancellationToken ct)
    {
        var port = config.GetValue<int>("Smtp:Port", 587);
        var user = config["Smtp:Username"] ?? "";
        var pass = config["Smtp:Password"] ?? "";
        var fromEmail = FirstNonEmpty(config["Smtp:FromEmail"], "noreply@hexsettlers.local")!;
        var fromName = FirstNonEmpty(config["Smtp:FromName"], "HexSettlers")!;
        var masked = MaskEmail(toEmail);

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(fromName, fromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        var bodyBuilder = new BodyBuilder { TextBody = plainText, HtmlBody = htmlBody };
        message.Body = bodyBuilder.ToMessageBody();

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(ProviderTimeout);

        using var client = new SmtpClient { Timeout = (int)ProviderTimeout.TotalMilliseconds };
        var sslOption = port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        await client.ConnectAsync(host, port, sslOption, timeoutCts.Token);
        if (!string.IsNullOrWhiteSpace(user))
            await client.AuthenticateAsync(user, pass, timeoutCts.Token);

        var result = await client.SendAsync(message, timeoutCts.Token);
        logger.LogInformation("{Kind} email sent via SMTP to {Email} ({Response})", emailKind, masked, result.ResponseText);
        await client.DisconnectAsync(true, timeoutCts.Token);
    }
}
