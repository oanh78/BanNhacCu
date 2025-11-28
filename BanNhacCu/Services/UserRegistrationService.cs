using BanNhacCu.Data;
using BanNhacCu.Models;
using Microsoft.AspNetCore.Identity;

namespace BanNhacCu.Services;

/// <summary>
/// Service xử lý đăng ký user - tạo cả AspNetUsers và NguoiDung
/// </summary>
public class UserRegistrationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;

    public UserRegistrationService(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    /// <summary>
    /// Đăng ký user mới - tạo cả ApplicationUser (Identity) và NguoiDung (Business)
    /// </summary>
    public async Task<RegistrationResult> RegisterUserAsync(
        string email,
        string password,
        string hoTen,
        string? soDienThoai = null,
        string? diaChi = null)
    {
        // 1. Tạo ApplicationUser (Identity)
        var applicationUser = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = false // Có thể bật email confirmation sau
        };

        var identityResult = await _userManager.CreateAsync(applicationUser, password);

        if (!identityResult.Succeeded)
        {
            return new RegistrationResult
            {
                Succeeded = false,
                Errors = identityResult.Errors.Select(e => e.Description).ToList()
            };
        }

        try
        {
            // 2. Gán role KhachHang mặc định
            await _userManager.AddToRoleAsync(applicationUser, "KhachHang");

            // 3. Tạo NguoiDung tương ứng
            var nguoiDung = new NguoiDung
            {
                TenDangNhap = email.Split('@')[0], // Lấy phần trước @ làm username
                MatKhau = "MANAGED_BY_IDENTITY", // Password được quản lý bởi Identity, không lưu plain text
                HoTen = hoTen,
                Email = email,
                SoDienThoai = soDienThoai,
                DiaChi = diaChi,
                VaiTro = "KhachHang",
                TrangThai = true,
                NgayTao = DateTime.Now,
                IdentityUserId = applicationUser.Id // Link với AspNetUsers
            };

            _context.NguoiDungs.Add(nguoiDung);
            await _context.SaveChangesAsync();

            // 4. Update MaNguoiDung trong ApplicationUser
            applicationUser.MaNguoiDung = nguoiDung.MaNguoiDung;
            await _userManager.UpdateAsync(applicationUser);

            return new RegistrationResult
            {
                Succeeded = true,
                UserId = applicationUser.Id,
                MaNguoiDung = nguoiDung.MaNguoiDung
            };
        }
        catch (Exception ex)
        {
            // Rollback: Xóa ApplicationUser nếu tạo NguoiDung thất bại
            await _userManager.DeleteAsync(applicationUser);

            return new RegistrationResult
            {
                Succeeded = false,
                Errors = new List<string> { $"Lỗi tạo thông tin người dùng: {ex.Message}" }
            };
        }
    }
}

/// <summary>
/// Kết quả đăng ký
/// </summary>
public class RegistrationResult
{
    public bool Succeeded { get; set; }
    public string? UserId { get; set; }
    public int? MaNguoiDung { get; set; }
    public List<string> Errors { get; set; } = new();
}
