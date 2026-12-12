using System.Net;
using MiniHttpServer.Framework.Content;

namespace MiniHttpServer.Framework.Handlers;

public class StaticFilesHandler : RequestHandler
{
    private readonly string _staticRoot;

    public StaticFilesHandler(string staticRoot)
    {
        _staticRoot = Path.GetFullPath(staticRoot);
    }

    public override async Task HandleAsync(HttpListenerContext context)
    {
        string method = context.Request.HttpMethod;
        if (method != "GET" && method != "HEAD")
        {
            await HandleNextAsync(context);
            return;
        }

        string urlPath = context.Request.Url?.AbsolutePath ?? "/";

        if (string.IsNullOrEmpty(urlPath) || urlPath == "/")
            urlPath = "/index.html";

        string relative = Uri.UnescapeDataString(urlPath).TrimStart('/')
            .Replace('/', Path.DirectorySeparatorChar);

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(Path.Combine(_staticRoot, relative));
        }
        catch
        {
            await HandleNextAsync(context);
            return;
        }

        string rootWithSep = _staticRoot.EndsWith(Path.DirectorySeparatorChar)
            ? _staticRoot
            : _staticRoot + Path.DirectorySeparatorChar;

        bool inRoot = fullPath.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase)
                      || string.Equals(fullPath, _staticRoot, StringComparison.OrdinalIgnoreCase);
        if (!inRoot)
        {
            await HandleNextAsync(context);
            return;
        }

        if (Directory.Exists(fullPath))
            fullPath = Path.Combine(fullPath, "index.html");

        if (!File.Exists(fullPath))
        {
            await HandleNextAsync(context);
            return;
        }

        try
        {
            byte[] data = await File.ReadAllBytesAsync(fullPath);
            context.Response.StatusCode = 200;
            context.Response.ContentType = MimeTypeProvider.Get(Path.GetExtension(fullPath));
            context.Response.ContentLength64 = data.Length;
            context.Response.Headers["Server"] = "MiniHttpServer/1.0";

            if (method != "HEAD")
                await context.Response.OutputStream.WriteAsync(data);

            context.Response.Close();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Static] Error: {ex.Message}");
            try
            {
                context.Response.StatusCode = 500;
                context.Response.Close();
            }
            catch { /* ignore */ }
        }
    }
}
