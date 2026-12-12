using System.Net;
using System.Reflection;
using System.Text;
using System.Web;
using MiniHttpServer.Framework.Attributes;

namespace MiniHttpServer.Framework.Handlers;

public class ControllersHandler : RequestHandler
{
    private readonly Assembly _assembly;

    public ControllersHandler(Assembly? assembly = null)
    {
        _assembly = assembly ?? Assembly.GetExecutingAssembly();
    }

    public override async Task HandleAsync(HttpListenerContext context)
    {
        string httpMethod = context.Request.HttpMethod;
        string path = context.Request.Url?.AbsolutePath ?? "/";

        string[] segments = path.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 2)
        {
            await HandleNextAsync(context);
            return;
        }

        string controllerName = segments[0];
        string actionName = segments[1];

        Type? controllerType = _assembly.GetTypes()
            .FirstOrDefault(t =>
                t.IsClass && !t.IsAbstract &&
                t.GetCustomAttribute<ControllerAttribute>() is not null &&
                string.Equals(t.Name, controllerName + "Controller", StringComparison.OrdinalIgnoreCase));

        if (controllerType is null)
        {
            await HandleNextAsync(context);
            return;
        }

        MethodInfo? action = controllerType
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(m =>
                string.Equals(m.Name, actionName, StringComparison.OrdinalIgnoreCase) &&
                HasHttpAttribute(m, httpMethod));

        if (action is null)
        {
            await HandleNextAsync(context);
            return;
        }

        object?[] args;
        try
        {
            args = await BindArgumentsAsync(action, context);
        }
        catch (ArgumentException ex)
        {
            await WriteTextAsync(context, 400, "Bad Request: " + ex.Message);
            return;
        }

        object? result;
        try
        {
            object controller = Activator.CreateInstance(controllerType)!;
            result = action.Invoke(controller, args);
        }
        catch (TargetInvocationException tie)
        {
            if (tie.InnerException is ArgumentException argEx)
            {
                await WriteTextAsync(context, 400, "Bad Request: " + argEx.Message);
            }
            else
            {
                string msg = tie.InnerException?.Message ?? tie.Message;
                Console.WriteLine($"[Controller] Error in {controllerName}.{actionName}: {msg}");
                await WriteTextAsync(context, 500, "Internal Server Error: " + msg);
            }
            return;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Controller] Error: {ex.Message}");
            await WriteTextAsync(context, 500, "Internal Server Error: " + ex.Message);
            return;
        }

        await WriteTextAsync(context, 200, result?.ToString() ?? string.Empty);
    }

    private static bool HasHttpAttribute(MethodInfo method, string httpMethod)
    {
        if (string.Equals(httpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            return method.GetCustomAttribute<GetAttribute>() is not null;

        if (string.Equals(httpMethod, "POST", StringComparison.OrdinalIgnoreCase))
            return method.GetCustomAttribute<PostAttribute>() is not null;

        return false;
    }

    private static async Task<object?[]> BindArgumentsAsync(MethodInfo action, HttpListenerContext context)
    {
        ParameterInfo[] parameters = action.GetParameters();
        object?[] values = new object?[parameters.Length];
        if (parameters.Length == 0)
            return values;

        var query = context.Request.QueryString;

        Dictionary<string, string> body = new(StringComparer.OrdinalIgnoreCase);
        if (string.Equals(context.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase)
            && context.Request.HasEntityBody)
        {
            string contentType = context.Request.ContentType ?? string.Empty;
            if (contentType.StartsWith("application/x-www-form-urlencoded",
                    StringComparison.OrdinalIgnoreCase))
            {
                using var reader = new StreamReader(
                    context.Request.InputStream,
                    context.Request.ContentEncoding ?? Encoding.UTF8);
                string raw = await reader.ReadToEndAsync();

                foreach (string pair in raw.Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] parts = pair.Split('=', 2);
                    string key = HttpUtility.UrlDecode(parts[0]);
                    string val = parts.Length > 1 ? HttpUtility.UrlDecode(parts[1]) : string.Empty;
                    if (!string.IsNullOrEmpty(key))
                        body[key] = val;
                }
            }
        }

        for (int i = 0; i < parameters.Length; i++)
        {
            ParameterInfo p = parameters[i];

            string? raw = null;
            if (body.TryGetValue(p.Name!, out string? bv))
                raw = bv;
            else
                raw = query[p.Name!];

            if (raw is null)
            {
                if (p.HasDefaultValue)
                {
                    values[i] = p.DefaultValue;
                    continue;
                }
                throw new ArgumentException($"Missing required parameter '{p.Name}'");
            }

            try
            {
                values[i] = ConvertValue(raw, p.ParameterType);
            }
            catch (Exception ex)
            {
                throw new ArgumentException(
                    $"Invalid value for parameter '{p.Name}': {ex.Message}");
            }
        }

        return values;
    }

    private static object? ConvertValue(string raw, Type targetType)
    {
        Type t = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (t == typeof(string)) return raw;
        if (t == typeof(int)) return int.Parse(raw);
        if (t == typeof(long)) return long.Parse(raw);
        if (t == typeof(short)) return short.Parse(raw);
        if (t == typeof(double)) return double.Parse(raw, System.Globalization.CultureInfo.InvariantCulture);
        if (t == typeof(float)) return float.Parse(raw, System.Globalization.CultureInfo.InvariantCulture);
        if (t == typeof(decimal)) return decimal.Parse(raw, System.Globalization.CultureInfo.InvariantCulture);
        if (t == typeof(bool)) return bool.Parse(raw);
        if (t == typeof(Guid)) return Guid.Parse(raw);
        if (t == typeof(DateTime)) return DateTime.Parse(raw);

        return Convert.ChangeType(raw, t, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static async Task WriteTextAsync(HttpListenerContext context, int status, string text)
    {
        try
        {
            byte[] data = Encoding.UTF8.GetBytes(text);
            context.Response.StatusCode = status;
            context.Response.ContentType = "text/plain; charset=utf-8";
            context.Response.ContentLength64 = data.Length;
            context.Response.Headers["Server"] = "MiniHttpServer/1.0";
            await context.Response.OutputStream.WriteAsync(data);
            context.Response.Close();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Write] Error: {ex.Message}");
        }
    }
}
