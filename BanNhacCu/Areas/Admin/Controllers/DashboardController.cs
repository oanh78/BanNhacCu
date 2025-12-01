using BanNhacCu.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;

    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        // Thống kê tổng quan
        ViewBag.TotalProducts = await _context.NhacCus.CountAsync(p => p.TrangThai);
        ViewBag.TotalCategories = await _context.DanhMucs.CountAsync(d => d.TrangThai);
        ViewBag.TotalUsers = await _context.NguoiDungs.CountAsync(u => u.TrangThai);
        ViewBag.TotalOrders = await _context.DonHangs.CountAsync();

        // Đơn hàng chờ xác nhận
        ViewBag.PendingOrders = await _context.DonHangs
            .Where(d => d.TrangThaiDonHang == "ChoXacNhan")
            .CountAsync();

        // Sản phẩm sắp hết hàng
        ViewBag.LowStockProducts = await _context.NhacCus
            .Where(p => p.TrangThai && p.SoLuongTon < 10)
            .CountAsync();

        // Doanh thu tháng này
        var currentMonth = DateTime.Now.Month;
        var currentYear = DateTime.Now.Year;
        ViewBag.MonthlyRevenue = await _context.DonHangs
            .Where(d => d.NgayDat.Month == currentMonth && d.NgayDat.Year == currentYear && d.TrangThaiThanhToan == "DaThanhToan")
            .SumAsync(d => (decimal?)d.TongThanhToan) ?? 0;

        // Đơn hàng mới nhất
        ViewBag.RecentOrders = await _context.DonHangs
            .Include(d => d.MaNguoiDungNavigation)
            .OrderByDescending(d => d.NgayDat)
            .Take(5)
            .ToListAsync();

        // Sản phẩm bán chạy
        ViewBag.TopProducts = await _context.ChiTietDonHangs
            .GroupBy(c => c.MaNhacCu)
            .Select(g => new { MaNhacCu = g.Key, SoLuongBan = g.Sum(c => c.SoLuong) })
            .OrderByDescending(x => x.SoLuongBan)
            .Take(5)
            .Join(_context.NhacCus, x => x.MaNhacCu, p => p.MaNhacCu, (x, p) => new { Product = p, x.SoLuongBan })
            .ToListAsync();

        return View();
    }
}
