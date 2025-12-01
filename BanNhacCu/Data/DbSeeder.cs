using BanNhacCu.Models;
using Microsoft.AspNetCore.Identity;

namespace BanNhacCu.Data;

/// <summary>
/// Service để seed dữ liệu mặc định cho database
/// </summary>
public class DbSeeder
{
    /// <summary>
    /// Seed roles mặc định và admin user
    /// </summary>
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

        // =============================================
        // 1. Seed Roles
        // =============================================
        string[] roleNames = { "Admin", "NhanVien", "KhachHang" };

        foreach (var roleName in roleNames)
        {
            // Kiểm tra role đã tồn tại chưa
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(roleName));
                if (result.Succeeded)
                {
                    Console.WriteLine($"✅ Đã tạo role: {roleName}");
                }
                else
                {
                    Console.WriteLine($"❌ Lỗi tạo role {roleName}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                }
            }
        }

        // =============================================
        // 2. Seed Admin User
        // =============================================
        const string adminEmail = "admin@bannhaccu.com";
        const string adminPassword = "Admin@123"; // Mật khẩu mạnh

        var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
        if (existingAdmin == null)
        {
            // Tạo ApplicationUser (Identity user)
            var adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true // Xác nhận email luôn cho admin
            };

            var result = await userManager.CreateAsync(adminUser, adminPassword);

            if (result.Succeeded)
            {
                // Gán role Admin
                await userManager.AddToRoleAsync(adminUser, "Admin");

                // Tạo NguoiDung tương ứng
                var nguoiDungAdmin = new NguoiDung
                {
                    TenDangNhap = "admin",
                    MatKhau = "MANAGED_BY_IDENTITY", // Không dùng nữa, password được quản lý bởi Identity
                    HoTen = "Quản trị viên",
                    Email = adminEmail,
                    SoDienThoai = "0123456789",
                    DiaChi = "Hà Nội",
                    VaiTro = "Admin",
                    TrangThai = true,
                    NgayTao = DateTime.Now,
                    IdentityUserId = adminUser.Id // Link với AspNetUsers
                };

                context.NguoiDungs.Add(nguoiDungAdmin);
                await context.SaveChangesAsync();

                // Update MaNguoiDung trong AspNetUsers
                adminUser.MaNguoiDung = nguoiDungAdmin.MaNguoiDung;
                await userManager.UpdateAsync(adminUser);

                Console.WriteLine($"✅ Đã tạo admin user: {adminEmail}");
                Console.WriteLine($"   Password: {adminPassword}");
                Console.WriteLine($"   MaNguoiDung: {nguoiDungAdmin.MaNguoiDung}");
            }
            else
            {
                Console.WriteLine($"❌ Lỗi tạo admin user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }
        else
        {
            Console.WriteLine($"ℹ️  Admin user đã tồn tại: {adminEmail}");
        }

        // =============================================
        // 3. Seed Admin Test User (Oanhadmin@gmail.com)
        // =============================================
        const string testAdminEmail = "Oanhadmin@gmail.com";
        const string testAdminPassword = "Oanh@123";

        var existingTestAdmin = await userManager.FindByEmailAsync(testAdminEmail);
        if (existingTestAdmin == null)
        {
            // Tạo ApplicationUser
            var testAdminUser = new ApplicationUser
            {
                UserName = testAdminEmail,
                Email = testAdminEmail,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(testAdminUser, testAdminPassword);

            if (result.Succeeded)
            {
                // Gán role Admin
                await userManager.AddToRoleAsync(testAdminUser, "Admin");

                // Tạo NguoiDung tương ứng
                var nguoiDungTestAdmin = new NguoiDung
                {
                    TenDangNhap = "oanhadmin",
                    MatKhau = "MANAGED_BY_IDENTITY",
                    HoTen = "Oanh Admin",
                    Email = testAdminEmail,
                    SoDienThoai = "0987654321",
                    DiaChi = "Test Address",
                    VaiTro = "Admin",
                    TrangThai = true,
                    NgayTao = DateTime.Now,
                    IdentityUserId = testAdminUser.Id
                };

                context.NguoiDungs.Add(nguoiDungTestAdmin);
                await context.SaveChangesAsync();

                testAdminUser.MaNguoiDung = nguoiDungTestAdmin.MaNguoiDung;
                await userManager.UpdateAsync(testAdminUser);

                Console.WriteLine($"✅ Đã tạo test admin user: {testAdminEmail}");
                Console.WriteLine($"   Password: {testAdminPassword}");
            }
        }
        else
        {
            Console.WriteLine($"ℹ️  Test admin user đã tồn tại: {testAdminEmail}");
        }
    }
}
