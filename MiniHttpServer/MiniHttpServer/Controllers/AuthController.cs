using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Services;

namespace MiniHttpServer.Controllers;

[Controller]
public class AuthController
{
    private readonly IEmailService _emailService = new EmailService();

    [Post]
    public string SendEmail(string name, string message)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Parameter 'name' is required.");
        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("Parameter 'message' is required.");

        Console.WriteLine($"[Auth] Sending email from form: name='{name}', message='{message}'");

        _emailService.Send(name, message);

        return $"OK. Email sent. name='{name}', message='{message}'";
    }
}