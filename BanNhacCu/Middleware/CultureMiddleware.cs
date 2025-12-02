using System.Globalization;

namespace BanNhacCu.Middleware;

/// <summary>
/// Middleware để set culture từ Session mỗi request
/// </summary>
public class CultureMiddleware
{
    private readonly RequestDelegate _next;

    public CultureMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Đọc culture từ Session
        var culture = context.Session.GetString("Culture");

        Console.WriteLine($"🔍 CultureMiddleware - Session Culture: {culture ?? "NULL"}");

        if (!string.IsNullOrEmpty(culture))
        {
            // Set culture cho request hiện tại
            var cultureInfo = new CultureInfo(culture);
            CultureInfo.CurrentCulture = cultureInfo;
            CultureInfo.CurrentUICulture = cultureInfo;

            // Set cho thread hiện tại
            Thread.CurrentThread.CurrentCulture = cultureInfo;
            Thread.CurrentThread.CurrentUICulture = cultureInfo;

            Console.WriteLine($"🔍 CultureMiddleware - Set culture to: {cultureInfo.Name}");
        }
        else
        {
            Console.WriteLine($"🔍 CultureMiddleware - No culture in session, using default: {CultureInfo.CurrentUICulture.Name}");
        }

        await _next(context);
    }
}

/// <summary>
/// Extension method để register middleware
/// </summary>
public static class CultureMiddlewareExtensions
{
    public static IApplicationBuilder UseCultureMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<CultureMiddleware>();
    }
}
