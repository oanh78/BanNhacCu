using BanNhacCu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using BanNhacCu.Models;
using BanNhacCu.ViewModels;

namespace BanNhacCu.Controllers;

/// <summary>
/// Controller xử lý authentication: Register, Login, Logout
/// </summary>
public class AccountController : Controller
{
    private readonly UserRegistrationService _registrationService;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public AccountController(
        UserRegistrationService registrationService,
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager)
    {
        _registrationService = registrationService;
        _signInManager = signInManager;
        _userManager = userManager;
    }

    // ==========================================
    // LOGIN
    // ==========================================

    // GET: /Account/Login
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // POST: /Account/Login
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (ModelState.IsValid)
        {
            // Đăng nhập với email và password
            var result = await _signInManager.PasswordSignInAsync(
                model.Email,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: false
            );

            if (result.Succeeded)
            {
                // Lấy user để kiểm tra role
                var user = await _userManager.FindByEmailAsync(model.Email);

                if (user != null)
                {
                    // Kiểm tra role và redirect tương ứng
                    var roles = await _userManager.GetRolesAsync(user);

                    // DEBUG: Log roles để kiểm tra
                    Console.WriteLine($"🔍 DEBUG - User: {user.Email}");
                    Console.WriteLine($"🔍 DEBUG - Roles: {string.Join(", ", roles)}");
                    Console.WriteLine($"🔍 DEBUG - Has Admin role: {roles.Contains("Admin")}");

                    if (roles.Contains("Admin"))
                    {
                        // Admin -> redirect to Admin Dashboard
                        TempData["SuccessMessage"] = $"Chào mừng Admin {user.Email}!";
                        return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
                    }
                    else
                    {
                        // User thường -> redirect to Home Index
                        TempData["SuccessMessage"] = $"Đăng nhập thành công! Chào mừng {user.Email}";

                        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                        {
                            return Redirect(model.ReturnUrl);
                        }

                        return RedirectToAction("Index", "Home", new { area = "Customer" });
                    }
                }
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Tài khoản đã bị khóa. Vui lòng thử lại sau.");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không chính xác.");
            }
        }

        return View(model);
    }

    // ==========================================
    // REGISTER
    // ==========================================

    // GET: /Account/Register
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        return View();
    }

    // POST: /Account/Register
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _registrationService.RegisterUserAsync(
                email: model.Email,
                password: model.Password,
                hoTen: model.HoTen,
                soDienThoai: model.SoDienThoai,
                diaChi: model.DiaChi
            );

            if (result.Succeeded)
            {
                // Tự động đăng nhập sau khi đăng ký
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user != null)
                {
                    await _signInManager.SignInAsync(user, isPersistent: false);
                    TempData["SuccessMessage"] = $"Đăng ký thành công! Chào mừng {model.HoTen}";
                    return RedirectToAction("Index", "Home", new { area = "Customer" });
                }
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }

        return View(model);
    }

    // ==========================================
    // LOGOUT
    // ==========================================

    // POST: /Account/Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        TempData["SuccessMessage"] = "Đã đăng xuất thành công";
        return RedirectToAction("Index", "Home", new { area = "Customer" });
    }
}
