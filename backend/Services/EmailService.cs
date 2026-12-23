using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace HexSettlers.Api.Services;

public interface IEmailService
{
    Task SendVerificationCodeAsync(string toEmail, string username, string code, CancellationToken ct = default);
}

public class EmailService(
    IHttpClientFactory httpClientFactory,
    IConfiguration config,
    IHostEnvironment env,
    ILogger<EmailService> logger) : IEmailService
{
    private const string ResendEndpoint = "https://api.resend.com/emails";

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();

    public async Task SendVerificationCodeAsync(string toEmail, string username, string code, CancellationToken ct = default)
    {
        var resendApiKey = FirstNonEmpty(config["Resend:ApiKey"], config["RESEND_API_KEY"]);
        if (resendApiKey != null)
        {
            await SendViaResendAsync(resendApiKey, toEmail, username, code, ct);
            return;
        }

        var smtpHost = FirstNonEmpty(config["Smtp:Host"]);
        if (smtpHost != null)
        {
            await SendViaSmtpAsync(smtpHost, toEmail, username, code, ct);
            return;
        }

        if (env.IsDevelopment())
        {
            logger.LogWarning("No Resend or SMTP email provider configured. [DEV EMAIL] To={Email} User={User} Code={Code}", toEmail, username, code);
            return;
        }

        throw new InvalidOperationException("No email provider is configured for this environment. Set Resend__ApiKey or Smtp__Host.");
    }

    private async Task SendViaResendAsync(string apiKey, string toEmail, string username, string code, CancellationToken ct)
    {
        var fromEmail = FirstNonEmpty(config["Resend:FromEmail"], config["RESEND_FROM_EMAIL"], "onboarding@resend.dev")!;
        var fromName = FirstNonEmpty(config["Resend:FromName"], config["Smtp:FromName"], "HexSettlers")!;
        var fromHeader = fromEmail.Contains('<') ? fromEmail : $"{fromName} <{fromEmail}>";

        var subject = $"Your HexSettlers verification code: {code}";
        var plainText = $"Hi {username},\n\nEnter this 6-digit verification code to create your account:\n\n    {code}\n\nThis code expires in 10 minutes.\nIf you didn't request this, ignore this email.";
        var safeUser = WebUtility.HtmlEncode(username);
        var safeCode = WebUtility.HtmlEncode(code);
        var htmlBody =
            $"<div style=\"font-family:Georgia,serif;color:#2b1d0e;max-width:460px;margin:0 auto;padding:20px;background:#fbf3df;border:2px solid #8b5a2b;border-radius:10px;\">" +
            $"<h2 style=\"margin-top:0;color:#5c3310;\">HexSettlers Verification</h2>" +
            $"<p>Hi <strong>{safeUser}</strong>,</p>" +
            $"<p>Enter this 6-digit verification code to complete your account registration:</p>" +
            $"<div style=\"font-size:28px;font-weight:bold;letter-spacing:6px;text-align:center;padding:14px;margin:16px 0;background:#fffdf7;border:1px solid #c5a47e;border-radius:6px;color:#7c2d12;\">{safeCode}</div>" +
            $"<p style=\"font-size:13px;color:#6b4f35;\">This code expires in 10 minutes. If you didn't request this, you can safely ignore this email.</p>" +
            $"</div>";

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

        using var resp = await http.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var errBody = await resp.Content.ReadAsStringAsync(ct);
            logger.LogError("Resend email API failed for {Email} with HTTP {StatusCode}: {Error}", toEmail, (int)resp.StatusCode, errBody);
            throw new InvalidOperationException($"Email delivery via Resend failed with HTTP {(int)resp.StatusCode}.");
        }

        logger.LogInformation("Verification email sent via Resend to {Email}", toEmail);
    }

    private async Task SendViaSmtpAsync(string host, string toEmail, string username, string code, CancellationToken ct)
    {
        var port = config.GetValue<int>("Smtp:Port", 587);
        var user = config["Smtp:Username"] ?? "";
        var pass = config["Smtp:Password"] ?? "";
        var fromEmail = FirstNonEmpty(config["Smtp:FromEmail"], "noreply@hexsettlers.local")!;
        var fromName = FirstNonEmpty(config["Smtp:FromName"], "HexSettlers")!;

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(fromName, fromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = $"Your HexSettlers verification code: {code}";
        message.Body = new TextPart("plain")
        {
            Text = $"Hi {username},\n\nEnter this 6-digit verification code to create your account:\n\n    {code}\n\nThis code expires in 10 minutes.\nIf you didn't request this, ignore this email."
        };

        using var client = new SmtpClient();
        var sslOption = port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        await client.ConnectAsync(host, port, sslOption, ct);
        if (!string.IsNullOrWhiteSpace(user))
            await client.AuthenticateAsync(user, pass, ct);

        var result = await client.SendAsync(message, ct);
        logger.LogInformation("Verification email sent via SMTP to {Email} ({Response})", toEmail, result.ResponseText);
        await client.DisconnectAsync(true, ct);
    }
}
