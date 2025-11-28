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

    public AccountController(
        UserRegistrationService registrationService,
        SignInManager<ApplicationUser> signInManager)
    {
        _registrationService = registrationService;
        _signInManager = signInManager;
    }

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
                TempData["SuccessMessage"] = $"Đăng ký thành công! Chào mừng {model.HoTen}";
                return RedirectToAction("Index", "Home");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }

        return View(model);
    }

    // POST: /Account/Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
