using BanNhacCu.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReviewsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int? rating, int page = 1)
    {
        var query = _context.DanhGia
            .Include(d => d.MaNhacCuNavigation)
            .Include(d => d.MaNguoiDungNavigation)
            .AsQueryable();

        if (rating.HasValue)
        {
            query = query.Where(d => d.DiemDanhGia == rating.Value);
        }

        var pageSize = 20;
        var reviews = await query
            .OrderByDescending(d => d.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling(await query.CountAsync() / (double)pageSize);

        return View(reviews);
    }

    public async Task<IActionResult> Reports()
    {
        var today = DateTime.Today;
        var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
        var startOfMonth = new DateTime(today.Year, today.Month, 1);
        var startOfYear = new DateTime(today.Year, 1, 1);

        var allOrders = await _context.DonHangs
            .Include(d => d.ChiTietDonHangs)
            .ThenInclude(c => c.MaNhacCuNavigation)
            .ThenInclude(n => n.MaDanhMucNavigation)
            .Where(d => d.TrangThaiDonHang != "DaHuy")
            .ToListAsync();

        // Revenue statistics
        ViewBag.TodayRevenue = allOrders.Where(o => o.NgayDat.Date == today).Sum(o => o.TongThanhToan);
        ViewBag.TodayOrders = allOrders.Count(o => o.NgayDat.Date == today);

        ViewBag.WeekRevenue = allOrders.Where(o => o.NgayDat >= startOfWeek).Sum(o => o.TongThanhToan);
        ViewBag.WeekOrders = allOrders.Count(o => o.NgayDat >= startOfWeek);

        ViewBag.MonthRevenue = allOrders.Where(o => o.NgayDat >= startOfMonth).Sum(o => o.TongThanhToan);
        ViewBag.MonthOrders = allOrders.Count(o => o.NgayDat >= startOfMonth);

        ViewBag.YearRevenue = allOrders.Where(o => o.NgayDat >= startOfYear).Sum(o => o.TongThanhToan);
        ViewBag.YearOrders = allOrders.Count(o => o.NgayDat >= startOfYear);

        // Top products
        var topProducts = allOrders
            .SelectMany(o => o.ChiTietDonHangs)
            .Where(c => c.MaNhacCuNavigation != null)
            .GroupBy(c => new { c.MaNhacCu, Product = c.MaNhacCuNavigation })
            .Select(g => new
            {
                Product = g.Key.Product,
                SoLuongBan = g.Sum(c => c.SoLuong),
                DoanhThu = g.Sum(c => c.ThanhTien)
            })
            .OrderByDescending(x => x.DoanhThu)
            .Take(10)
            .ToList();

        ViewBag.TopProducts = topProducts;

        // Category revenue
        var categoryRevenue = allOrders
            .SelectMany(o => o.ChiTietDonHangs)
            .Where(c => c.MaNhacCuNavigation != null && c.MaNhacCuNavigation.MaDanhMucNavigation != null)
            .GroupBy(c => c.MaNhacCuNavigation.MaDanhMucNavigation)
            .Select(g => new
            {
                Category = g.Key,
                ProductCount = g.Select(c => c.MaNhacCu).Distinct().Count(),
                SoLuongBan = g.Sum(c => c.SoLuong),
                DoanhThu = g.Sum(c => c.ThanhTien)
            })
            .OrderByDescending(x => x.DoanhThu)
            .ToList();

        ViewBag.CategoryRevenue = categoryRevenue;

        return View();
    }
}
