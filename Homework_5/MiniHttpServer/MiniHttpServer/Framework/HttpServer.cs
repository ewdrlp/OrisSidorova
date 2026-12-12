using System.Net;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Handlers;

namespace MiniHttpServer.Framework;

public class HttpServer
{
    private readonly HttpListener _listener = new();
    private readonly ServerSettings _settings;
    private readonly RequestHandler _chain;
    private bool _running;

    public HttpServer(ServerSettings settings)
    {
        _settings = settings;
        _listener.Prefixes.Add($"http://{settings.Host}:{settings.Port}/");

        var staticHandler = new StaticFilesHandler(settings.StaticDirectoryPath);
        var controllersHandler = new ControllersHandler();
        var notFoundHandler = new NotFoundHandler();

        staticHandler
            .SetNext(controllersHandler)
            .SetNext(notFoundHandler);

        _chain = staticHandler;
    }

    public async Task StartAsync()
    {
        _listener.Start();
        _running = true;
        Console.WriteLine($"[Server] Запущен: http://{_settings.Host}:{_settings.Port}/");

        while (_running)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (HttpListenerException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }

            _ = Task.Run(async () =>
            {
                try
                {
                    Console.WriteLine($"[Request] {context.Request.HttpMethod} {context.Request.Url?.AbsolutePath}");
                    await _chain.HandleAsync(context);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Server] Unhandled: {ex.Message}");
                    try
                    {
                        context.Response.StatusCode = 500;
                        context.Response.Close();
                    }
                    catch { /* ignore */ }
                }
            });
        }
    }

    public void Stop()
    {
        if (!_running) return;
        _running = false;
        try { _listener.Stop(); } catch { /* ignore */ }
        try { _listener.Close(); } catch { /* ignore */ }
        Console.WriteLine("[Server] Остановлен.");
    }
}