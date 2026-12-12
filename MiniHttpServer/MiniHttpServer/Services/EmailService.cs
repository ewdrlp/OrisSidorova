using System.Net;
using System.Net.Mail;

namespace MiniHttpServer.Services;

public class EmailService : IEmailService
{
    private readonly string _host;
    private readonly int _port;
    private readonly string _from;
    private readonly string _to;
    private readonly string _user;
    private readonly string _password;

    public EmailService()
    {
        _host = Env("SMTP_HOST", "localhost");
        _port = int.TryParse(Env("SMTP_PORT", "1025"), out var p) ? p : 1025;
        _from = Env("SMTP_FROM", "demo@example.com");
        _to = Env("SMTP_TO", "demo@example.com");
        _user = Env("SMTP_USER", "");
        _password = Env("SMTP_PASSWORD", "");
    }

    public void Send(string name, string message)
    {
        var mail = new MailMessage(_from, _to)
        {
            Subject = "HomeWork_5 — учебное сообщение",
            Body = $"""
                Учебное сообщение (без секретных данных).

                Name:    {name}
                Message: {message}

                Отправлено из MiniHttpServer (HomeWork_5).
                """,
            IsBodyHtml = false
        };

        using var client = new SmtpClient(_host, _port)
        {
            EnableSsl = true,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = 15000
        };

        if (!string.IsNullOrEmpty(_user))
            client.Credentials = new NetworkCredential(_user, _password);

        try
        {
            client.Send(mail);
            Console.WriteLine($"[SMTP] Email sent to {_to}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SMTP] Failed: {ex.Message}");
            Console.WriteLine("[SMTP] Hint: запустите MailHog на localhost:1025 или Papercut на localhost:25,");
            Console.WriteLine("       либо задайте SMTP_HOST/SMTP_PORT в launchSettings.json.");
            throw new InvalidOperationException(
                $"Email sending failed: {ex.Message}", ex);
        }
    }

    private static string Env(string key, string fallback) =>
        Environment.GetEnvironmentVariable(key) is { Length: > 0 } v ? v : fallback;
}
