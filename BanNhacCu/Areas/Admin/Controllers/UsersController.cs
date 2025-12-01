using BanNhacCu.Data;
using BanNhacCu.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<NguoiDung> _passwordHasher;
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(ApplicationDbContext context, IPasswordHasher<NguoiDung> passwordHasher, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _userManager = userManager;
    }

    // GET: /admin/users
    public async Task<IActionResult> Index(string? search, string? role, int page = 1)
    {
        // Statistics
        var totalUsers = await _context.NguoiDungs.CountAsync();
        var activeUsers = await _context.NguoiDungs.CountAsync(u => u.TrangThai);
        var inactiveUsers = totalUsers - activeUsers;
        var adminCount = await _context.NguoiDungs.CountAsync(u => u.VaiTro == "Admin");
        var customerCount = await _context.NguoiDungs.CountAsync(u => u.VaiTro == "KhachHang");

        ViewBag.TotalUsers = totalUsers;
        ViewBag.ActiveUsers = activeUsers;
        ViewBag.InactiveUsers = inactiveUsers;
        ViewBag.AdminCount = adminCount;
        ViewBag.CustomerCount = customerCount;

        // Query
        var query = _context.NguoiDungs.AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(u => u.HoTen.Contains(search) || u.Email.Contains(search) || u.TenDangNhap.Contains(search));
        }

        if (!string.IsNullOrEmpty(role))
        {
            query = query.Where(u => u.VaiTro == role);
        }

        var pageSize = 20;
        var users = await query
            .OrderByDescending(u => u.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling(await query.CountAsync() / (double)pageSize);
        ViewBag.Search = search;
        ViewBag.Role = role;

        return View(users);
    }

    // GET: /admin/users/create
    public IActionResult Create()
    {
        return View();
    }

    // POST: /admin/users/create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(NguoiDung model, string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
        {
            ModelState.AddModelError("password", "Mật khẩu phải có ít nhất 6 ký tự");
        }

        // Kiểm tra username đã tồn tại
        if (await _context.NguoiDungs.AnyAsync(u => u.TenDangNhap == model.TenDangNhap))
        {
            ModelState.AddModelError("TenDangNhap", "Tên đăng nhập đã tồn tại");
        }

        // Kiểm tra email đã tồn tại (check cả 2 bảng)
        if (await _context.NguoiDungs.AnyAsync(u => u.Email == model.Email))
        {
            ModelState.AddModelError("Email", "Email đã tồn tại");
        }

        if (await _userManager.FindByEmailAsync(model.Email) != null)
        {
            ModelState.AddModelError("Email", "Email đã được sử dụng");
        }

        // Remove MatKhau validation vì dùng password parameter
        ModelState.Remove("MatKhau");

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Set default role nếu chưa chọn
        if (string.IsNullOrEmpty(model.VaiTro))
        {
            model.VaiTro = "KhachHang";
        }

        // BƯỚC 1: Tạo Identity User (AspNetUsers)
        var identityUser = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(identityUser, password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        // BƯỚC 2: Gán role cho Identity User
        await _userManager.AddToRoleAsync(identityUser, model.VaiTro);

        // BƯỚC 3: Tạo NguoiDung và link với Identity User
        model.MatKhau = _passwordHasher.HashPassword(model, password);
        model.NgayTao = DateTime.Now;
        model.TrangThai = true;
        model.IdentityUserId = identityUser.Id; // Link to Identity

        _context.NguoiDungs.Add(model);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Tạo người dùng '{model.HoTen}' thành công! Có thể đăng nhập bằng email: {model.Email}";
        return RedirectToAction(nameof(Index));
    }

    // GET: /admin/users/edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _context.NguoiDungs.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        return View(user);
    }

    // POST: /admin/users/edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, NguoiDung model, string? newPassword)
    {
        if (id != model.MaNguoiDung)
        {
            return BadRequest();
        }

        var existingUser = await _context.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(u => u.MaNguoiDung == id);
        if (existingUser == null)
        {
            return NotFound();
        }

        // Kiểm tra username đã tồn tại (ngoại trừ user hiện tại)
        if (await _context.NguoiDungs.AnyAsync(u => u.TenDangNhap == model.TenDangNhap && u.MaNguoiDung != id))
        {
            ModelState.AddModelError("TenDangNhap", "Tên đăng nhập đã tồn tại");
        }

        // Kiểm tra email đã tồn tại (ngoại trừ user hiện tại)
        if (await _context.NguoiDungs.AnyAsync(u => u.Email == model.Email && u.MaNguoiDung != id))
        {
            ModelState.AddModelError("Email", "Email đã tồn tại");
        }

        // Remove MatKhau validation vì dùng newPassword parameter
        ModelState.Remove("MatKhau");

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Giữ nguyên một số fields
        model.NgayTao = existingUser.NgayTao;
        model.NgayCapNhat = DateTime.Now;
        model.IdentityUserId = existingUser.IdentityUserId; // Giữ nguyên link

        // Update Identity User nếu có
        if (!string.IsNullOrEmpty(existingUser.IdentityUserId))
        {
            var identityUser = await _userManager.FindByIdAsync(existingUser.IdentityUserId);
            if (identityUser != null)
            {
                // Update email nếu thay đổi
                if (identityUser.Email != model.Email)
                {
                    identityUser.Email = model.Email;
                    identityUser.UserName = model.Email;
                    await _userManager.UpdateAsync(identityUser);
                }

                // Update password nếu có
                if (!string.IsNullOrWhiteSpace(newPassword))
                {
                    if (newPassword.Length < 6)
                    {
                        ModelState.AddModelError("newPassword", "Mật khẩu phải có ít nhất 6 ký tự");
                        return View(model);
                    }
                    var token = await _userManager.GeneratePasswordResetTokenAsync(identityUser);
                    await _userManager.ResetPasswordAsync(identityUser, token, newPassword);
                    model.MatKhau = _passwordHasher.HashPassword(model, newPassword);
                }
                else
                {
                    model.MatKhau = existingUser.MatKhau;
                }

                // Update role nếu thay đổi
                var currentRoles = await _userManager.GetRolesAsync(identityUser);
                if (!currentRoles.Contains(model.VaiTro))
                {
                    await _userManager.RemoveFromRolesAsync(identityUser, currentRoles);
                    await _userManager.AddToRoleAsync(identityUser, model.VaiTro);
                }

                // Update LockoutEnabled
                identityUser.LockoutEnabled = !model.TrangThai;
                if (!model.TrangThai)
                {
                    identityUser.LockoutEnd = DateTimeOffset.MaxValue; // Lock forever
                }
                else
                {
                    identityUser.LockoutEnd = null; // Unlock
                }
                await _userManager.UpdateAsync(identityUser);
            }
        }
        else
        {
            // Nếu có đổi password
            if (!string.IsNullOrWhiteSpace(newPassword))
            {
                if (newPassword.Length < 6)
                {
                    ModelState.AddModelError("newPassword", "Mật khẩu phải có ít nhất 6 ký tự");
                    return View(model);
                }
                model.MatKhau = _passwordHasher.HashPassword(model, newPassword);
            }
            else
            {
                model.MatKhau = existingUser.MatKhau;
            }
        }

        _context.Update(model);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Cập nhật người dùng '{model.HoTen}' thành công!";
        return RedirectToAction(nameof(Index));
    }

    // GET: /admin/users/details/5
    public async Task<IActionResult> Details(int id)
    {
        var user = await _context.NguoiDungs
            .Include(u => u.DonHangs)
            .Include(u => u.DanhGia)
                .ThenInclude(dg => dg.MaNhacCuNavigation)
            .FirstOrDefaultAsync(u => u.MaNguoiDung == id);

        if (user == null)
        {
            return NotFound();
        }

        // Statistics
        var totalOrders = user.DonHangs.Count;
        var completedOrders = user.DonHangs.Count(o => o.TrangThaiDonHang == "DaGiao");
        var totalSpent = user.DonHangs
            .Where(o => o.TrangThaiDonHang != "DaHuy")
            .Sum(o => o.TongTien);
        var totalReviews = user.DanhGia.Count;

        ViewBag.TotalOrders = totalOrders;
        ViewBag.CompletedOrders = completedOrders;
        ViewBag.TotalSpent = totalSpent;
        ViewBag.TotalReviews = totalReviews;

        // Recent orders (last 10)
        ViewBag.RecentOrders = user.DonHangs
            .OrderByDescending(o => o.NgayDat)
            .Take(10)
            .ToList();

        // Recent reviews (last 5)
        ViewBag.RecentReviews = user.DanhGia
            .OrderByDescending(dg => dg.NgayTao)
            .Take(5)
            .ToList();

        return View(user);
    }

    // POST: /admin/users/delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _context.NguoiDungs.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        // Soft delete - khóa tài khoản
        user.TrangThai = false;
        user.NgayCapNhat = DateTime.Now;

        // Lock Identity User nếu có
        if (!string.IsNullOrEmpty(user.IdentityUserId))
        {
            var identityUser = await _userManager.FindByIdAsync(user.IdentityUserId);
            if (identityUser != null)
            {
                identityUser.LockoutEnabled = true;
                identityUser.LockoutEnd = DateTimeOffset.MaxValue;
                await _userManager.UpdateAsync(identityUser);
            }
        }

        _context.Update(user);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Đã khóa tài khoản '{user.HoTen}'";
        return RedirectToAction(nameof(Index));
    }

    // POST: /admin/users/restore/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(int id)
    {
        var user = await _context.NguoiDungs.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        // Mở khóa tài khoản
        user.TrangThai = true;
        user.NgayCapNhat = DateTime.Now;

        // Unlock Identity User nếu có
        if (!string.IsNullOrEmpty(user.IdentityUserId))
        {
            var identityUser = await _userManager.FindByIdAsync(user.IdentityUserId);
            if (identityUser != null)
            {
                identityUser.LockoutEnd = null;
                await _userManager.UpdateAsync(identityUser);
            }
        }

        _context.Update(user);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Đã mở khóa tài khoản '{user.HoTen}'";
        return RedirectToAction(nameof(Index));
    }

    // POST: /admin/users/changerole/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(int id, string newRole)
    {
        var user = await _context.NguoiDungs.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        if (newRole != "Admin" && newRole != "KhachHang")
        {
            return BadRequest("Role không hợp lệ");
        }

        var oldRole = user.VaiTro;
        user.VaiTro = newRole;
        user.NgayCapNhat = DateTime.Now;

        // Update role trong Identity User nếu có
        if (!string.IsNullOrEmpty(user.IdentityUserId))
        {
            var identityUser = await _userManager.FindByIdAsync(user.IdentityUserId);
            if (identityUser != null)
            {
                var currentRoles = await _userManager.GetRolesAsync(identityUser);
                await _userManager.RemoveFromRolesAsync(identityUser, currentRoles);
                await _userManager.AddToRoleAsync(identityUser, newRole);
            }
        }

        _context.Update(user);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Đã đổi role của '{user.HoTen}' từ '{oldRole}' → '{newRole}'";
        return RedirectToAction(nameof(Details), new { id });
    }
}
