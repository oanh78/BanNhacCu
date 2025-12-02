using System.Globalization;
using Microsoft.AspNetCore.Mvc;

namespace BanNhacCu.Controllers;

/// <summary>
/// Controller xử lý chuyển đổi ngôn ngữ
/// </summary>
public class LanguageController : Controller
{
    // POST: /Language/Change
    [HttpPost]
    public IActionResult Change(string culture, string returnUrl)
    {
        Console.WriteLine($"🌐 DEBUG - LanguageController.Change called");
        Console.WriteLine($"🌐 DEBUG - Requested culture: {culture}");
        Console.WriteLine($"🌐 DEBUG - Return URL: {returnUrl}");

        // Validate culture
        var supportedCultures = new[] { "vi-VN", "en-US" };
        if (!supportedCultures.Contains(culture))
        {
            culture = "vi-VN"; // Default
        }

        // Lưu vào Session
        HttpContext.Session.SetString("Culture", culture);
        Console.WriteLine($"🌐 DEBUG - Saved to Session: {culture}");

        // Verify session
        var savedCulture = HttpContext.Session.GetString("Culture");
        Console.WriteLine($"🌐 DEBUG - Read back from Session: {savedCulture}");

        // Set culture cho request hiện tại
        CultureInfo.CurrentCulture = new CultureInfo(culture);
        CultureInfo.CurrentUICulture = new CultureInfo(culture);
        Console.WriteLine($"🌐 DEBUG - CurrentUICulture set to: {CultureInfo.CurrentUICulture.Name}");

        // Redirect về trang trước đó hoặc home
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            Console.WriteLine($"🌐 DEBUG - Redirecting to: {returnUrl}");
            return Redirect(returnUrl);
        }

        Console.WriteLine($"🌐 DEBUG - Redirecting to Admin Dashboard");
        return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
    }
}
