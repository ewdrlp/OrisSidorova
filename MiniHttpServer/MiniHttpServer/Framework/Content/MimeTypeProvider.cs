namespace MiniHttpServer.Framework.Content;

public static class MimeTypeProvider
{
    private static readonly Dictionary<string, string> _types =
        new(StringComparer.OrdinalIgnoreCase)
    {
        { ".html",  "text/html; charset=utf-8" },
        { ".htm",   "text/html; charset=utf-8" },
        { ".css",   "text/css; charset=utf-8" },
        { ".js",    "text/javascript; charset=utf-8" },
        { ".mjs",   "text/javascript; charset=utf-8" },
        { ".json",  "application/json; charset=utf-8" },
        { ".xml",   "application/xml; charset=utf-8" },
        { ".txt",   "text/plain; charset=utf-8" },
        { ".png",   "image/png" },
        { ".jpg",   "image/jpeg" },
        { ".jpeg",  "image/jpeg" },
        { ".gif",   "image/gif" },
        { ".svg",   "image/svg+xml" },
        { ".ico",   "image/x-icon" },
        { ".webp",  "image/webp" },
        { ".woff",  "font/woff" },
        { ".woff2", "font/woff2" },
        { ".ttf",   "font/ttf" },
        { ".otf",   "font/otf" },
        { ".eot",   "application/vnd.ms-fontobject" },
        { ".pdf",   "application/pdf" },
        { ".mp4",   "video/mp4" },
        { ".webm",  "video/webm" },
        { ".mp3",   "audio/mpeg" },
        { ".wav",   "audio/wav" }
    };

    public static string Get(string extension) =>
        _types.TryGetValue(extension ?? string.Empty, out var type)
            ? type
            : "application/octet-stream";
}
