using MiniHttpServer.Framework;
using MiniHttpServer.Framework.Configuration;

try
{
    var settings = ConfigurationManager.Instance.Settings;
    var server = new HttpServer(settings);

    Console.WriteLine("Введите 'stop' для остановки сервера.");
    await server.StartAsync();

    string? command;
    do
    {
        command = Console.ReadLine();
    } while (!string.Equals(command?.Trim(), "stop", StringComparison.OrdinalIgnoreCase));

    Console.WriteLine("Остановка сервера...");
    server.Stop();
    Console.WriteLine("Сервер остановлен.");
}
catch (Exception ex)
{
    Console.WriteLine($"Критическая ошибка: {ex.Message}");
    Console.WriteLine(ex);
    Environment.ExitCode = 1;
}
