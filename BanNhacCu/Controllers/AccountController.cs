using BanNhacCu.Data;
using BanNhacCu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BanNhacCu.Models;
using BanNhacCu.ViewModels;

namespace BanNhacCu.Controllers;

/// <summary>
/// Controller xử lý authentication: Register, Login, Logout, Profile
/// </summary>
public class AccountController : Controller
{
    private readonly UserRegistrationService _registrationService;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<NguoiDung> _passwordHasher;

    public AccountController(
        UserRegistrationService registrationService,
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context,
        IPasswordHasher<NguoiDung> passwordHasher)
    {
        _registrationService = registrationService;
        _signInManager = signInManager;
        _userManager = userManager;
        _context = context;
        _passwordHasher = passwordHasher;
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

    // ==========================================
    // PROFILE
    // ==========================================

    // GET: /Account/Profile
    [HttpGet]
    [Route("Account/Profile")]
    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var identityUser = await _userManager.GetUserAsync(User);
        if (identityUser == null)
        {
            return RedirectToAction(nameof(Login));
        }

        // Lấy thông tin từ NguoiDung table
        var nguoiDung = await _context.NguoiDungs
            .FirstOrDefaultAsync(u => u.IdentityUserId == identityUser.Id);

        if (nguoiDung == null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy thông tin người dùng";
            return RedirectToAction("Index", "Home", new { area = "Customer" });
        }

        // Map to ViewModel
        var model = new ProfileViewModel
        {
            HoTen = nguoiDung.HoTen,
            Email = nguoiDung.Email,
            SoDienThoai = nguoiDung.SoDienThoai,
            DiaChi = nguoiDung.DiaChi,
            TenDangNhap = nguoiDung.TenDangNhap,
            NgayTao = nguoiDung.NgayTao,
            VaiTro = nguoiDung.VaiTro
        };

        return View(model);
    }

    // POST: /Account/Profile
    [HttpPost]
    [Route("Account/Profile")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var identityUser = await _userManager.GetUserAsync(User);
        if (identityUser == null)
        {
            return RedirectToAction(nameof(Login));
        }

        var nguoiDung = await _context.NguoiDungs
            .FirstOrDefaultAsync(u => u.IdentityUserId == identityUser.Id);

        if (nguoiDung == null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy thông tin người dùng";
            return RedirectToAction("Index", "Home", new { area = "Customer" });
        }

        // Kiểm tra email mới có trùng với user khác không
        if (model.Email != nguoiDung.Email)
        {
            var existingUser = await _context.NguoiDungs
                .AnyAsync(u => u.Email == model.Email && u.MaNguoiDung != nguoiDung.MaNguoiDung);

            if (existingUser)
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng bởi người dùng khác");
            }

            var existingIdentity = await _userManager.FindByEmailAsync(model.Email);
            if (existingIdentity != null && existingIdentity.Id != identityUser.Id)
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng");
            }
        }

        // Nếu user muốn đổi mật khẩu
        if (!string.IsNullOrWhiteSpace(model.NewPassword))
        {
            if (string.IsNullOrWhiteSpace(model.CurrentPassword))
            {
                ModelState.AddModelError("CurrentPassword", "Vui lòng nhập mật khẩu hiện tại");
            }
            else
            {
                // Verify current password
                var passwordValid = await _userManager.CheckPasswordAsync(identityUser, model.CurrentPassword);
                if (!passwordValid)
                {
                    ModelState.AddModelError("CurrentPassword", "Mật khẩu hiện tại không đúng");
                }
            }
        }

        // Keep read-only fields
        model.TenDangNhap = nguoiDung.TenDangNhap;
        model.NgayTao = nguoiDung.NgayTao;
        model.VaiTro = nguoiDung.VaiTro;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            // Update NguoiDung table
            nguoiDung.HoTen = model.HoTen;
            nguoiDung.Email = model.Email;
            nguoiDung.SoDienThoai = model.SoDienThoai;
            nguoiDung.DiaChi = model.DiaChi;
            nguoiDung.NgayCapNhat = DateTime.Now;

            // Update Identity User
            if (identityUser.Email != model.Email)
            {
                identityUser.Email = model.Email;
                identityUser.UserName = model.Email;
                identityUser.NormalizedEmail = model.Email.ToUpper();
                identityUser.NormalizedUserName = model.Email.ToUpper();
                await _userManager.UpdateAsync(identityUser);
            }

            // Update password if provided
            if (!string.IsNullOrWhiteSpace(model.NewPassword) && !string.IsNullOrWhiteSpace(model.CurrentPassword))
            {
                var changePasswordResult = await _userManager.ChangePasswordAsync(
                    identityUser,
                    model.CurrentPassword,
                    model.NewPassword
                );

                if (changePasswordResult.Succeeded)
                {
                    // Update NguoiDung password hash
                    nguoiDung.MatKhau = _passwordHasher.HashPassword(nguoiDung, model.NewPassword);
                    TempData["SuccessMessage"] = "Cập nhật thông tin và mật khẩu thành công!";
                }
                else
                {
                    foreach (var error in changePasswordResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return View(model);
                }
            }
            else
            {
                TempData["SuccessMessage"] = "Cập nhật thông tin thành công!";
            }

            _context.Update(nguoiDung);
            await _context.SaveChangesAsync();

            // Re-sign in to update claims
            await _signInManager.RefreshSignInAsync(identityUser);

            return RedirectToAction(nameof(Profile));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"Có lỗi xảy ra: {ex.Message}");
            return View(model);
        }
    }
}
