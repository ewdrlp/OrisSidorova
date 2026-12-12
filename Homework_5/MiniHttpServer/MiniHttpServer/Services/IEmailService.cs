namespace MiniHttpServer.Services;

public interface IEmailService
{
    void Send(string name, string message);
}
