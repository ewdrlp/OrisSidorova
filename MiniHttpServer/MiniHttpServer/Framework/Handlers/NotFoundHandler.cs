using System.Net;
using System.Text;

namespace MiniHttpServer.Framework.Handlers;

public class NotFoundHandler : RequestHandler
{
    public override async Task HandleAsync(HttpListenerContext context)
    {
        try
        {
            byte[] data = Encoding.UTF8.GetBytes("404 Not Found");
            context.Response.StatusCode = 404;
            context.Response.ContentType = "text/plain; charset=utf-8";
            context.Response.ContentLength64 = data.Length;
            context.Response.Headers["Server"] = "MiniHttpServer/1.0";
            await context.Response.OutputStream.WriteAsync(data);
            context.Response.Close();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[NotFound] Error: {ex.Message}");
        }
    }
}
