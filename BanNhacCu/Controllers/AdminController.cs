using BanNhacCu.Data;
using BanNhacCu.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Controllers;

/// <summary>
/// Controller dành riêng cho Admin - yêu cầu role "Admin"
/// </summary>
[Authorize(Roles = "Admin")] // CHỈ Admin mới truy cập được
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AdminController> _logger;

    public AdminController(ApplicationDbContext context, ILogger<AdminController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // ==========================================
    // DASHBOARD - Trang chủ Admin
    // ==========================================

    // GET: /Admin hoặc /Admin/Index
    public async Task<IActionResult> Index()
    {
        // Thống kê tổng quan
        var totalProducts = await _context.NhacCus.CountAsync(p => p.TrangThai);
        var totalCategories = await _context.DanhMucs.CountAsync(d => d.TrangThai);
        var totalUsers = await _context.NguoiDungs.CountAsync(u => u.TrangThai);
        var totalOrders = await _context.DonHangs.CountAsync();

        // Đơn hàng chờ xác nhận
        var pendingOrders = await _context.DonHangs
            .Where(d => d.TrangThaiDonHang == "ChoXacNhan")
            .CountAsync();

        // Sản phẩm sắp hết hàng (tồn kho < 10)
        var lowStockProducts = await _context.NhacCus
            .Where(p => p.TrangThai && p.SoLuongTon < 10)
            .CountAsync();

        // Doanh thu tháng này
        var currentMonth = DateTime.Now.Month;
        var currentYear = DateTime.Now.Year;
        var monthlyRevenue = await _context.DonHangs
            .Where(d => d.NgayDat.Month == currentMonth && d.NgayDat.Year == currentYear && d.TrangThaiThanhToan == "DaThanhToan")
            .SumAsync(d => (decimal?)d.TongThanhToan) ?? 0;

        // Đơn hàng mới nhất (5 đơn)
        var recentOrders = await _context.DonHangs
            .Include(d => d.MaNguoiDungNavigation)
            .OrderByDescending(d => d.NgayDat)
            .Take(5)
            .ToListAsync();

        // Sản phẩm bán chạy (top 5)
        var topProducts = await _context.ChiTietDonHangs
            .GroupBy(c => c.MaNhacCu)
            .Select(g => new
            {
                MaNhacCu = g.Key,
                SoLuongBan = g.Sum(c => c.SoLuong)
            })
            .OrderByDescending(x => x.SoLuongBan)
            .Take(5)
            .Join(_context.NhacCus, x => x.MaNhacCu, p => p.MaNhacCu, (x, p) => new { Product = p, x.SoLuongBan })
            .ToListAsync();

        ViewBag.TotalProducts = totalProducts;
        ViewBag.TotalCategories = totalCategories;
        ViewBag.TotalUsers = totalUsers;
        ViewBag.TotalOrders = totalOrders;
        ViewBag.PendingOrders = pendingOrders;
        ViewBag.LowStockProducts = lowStockProducts;
        ViewBag.MonthlyRevenue = monthlyRevenue;
        ViewBag.RecentOrders = recentOrders;
        ViewBag.TopProducts = topProducts;

        return View();
    }

    // ==========================================
    // QUẢN LÝ SẢN PHẨM
    // ==========================================

    // GET: /Admin/Products
    public async Task<IActionResult> Products(string? search, int? categoryId, int page = 1)
    {
        var query = _context.NhacCus
            .Include(p => p.MaDanhMucNavigation)
            .AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(p => p.TenNhacCu.Contains(search) || (p.ThuongHieu != null && p.ThuongHieu.Contains(search)));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.MaDanhMuc == categoryId.Value);
        }

        var pageSize = 20;
        var products = await query
            .OrderByDescending(p => p.MaNhacCu)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Categories = await _context.DanhMucs.Where(d => d.TrangThai).ToListAsync();
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling(await query.CountAsync() / (double)pageSize);

        return View(products);
    }

    // ==========================================
    // QUẢN LÝ DANH MỤC
    // ==========================================

    // GET: /Admin/Categories
    public async Task<IActionResult> Categories()
    {
        var categories = await _context.DanhMucs
            .Include(d => d.NhacCus)
            .OrderBy(d => d.TenDanhMuc)
            .ToListAsync();

        return View(categories);
    }

    // ==========================================
    // QUẢN LÝ ĐỌN HÀNG
    // ==========================================

    // GET: /Admin/Orders
    public async Task<IActionResult> Orders(string? status, DateTime? fromDate, DateTime? toDate, string? search, int page = 1)
    {
        var query = _context.DonHangs
            .Include(d => d.MaNguoiDungNavigation)
            .AsQueryable();

        // Lọc theo trạng thái
        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(d => d.TrangThaiDonHang == status);
        }

        // Lọc theo ngày
        if (fromDate.HasValue)
        {
            query = query.Where(d => d.NgayDat >= fromDate.Value);
        }
        if (toDate.HasValue)
        {
            query = query.Where(d => d.NgayDat <= toDate.Value.AddDays(1));
        }

        // Tìm kiếm theo mã đơn hàng hoặc tên khách
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(d => d.MaDonHangCode.Contains(search) || d.TenNguoiNhan.Contains(search));
        }

        var pageSize = 20;
        var orders = await query
            .OrderByDescending(d => d.NgayDat)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling(await query.CountAsync() / (double)pageSize);

        return View(orders);
    }

    // GET: /Admin/OrderDetails/5
    public async Task<IActionResult> OrderDetails(int id)
    {
        var order = await _context.DonHangs
            .Include(d => d.MaNguoiDungNavigation)
            .Include(d => d.ChiTietDonHangs)
                .ThenInclude(c => c.MaNhacCuNavigation)
            .FirstOrDefaultAsync(d => d.MaDonHang == id);

        if (order == null)
        {
            return NotFound();
        }

        return View(order);
    }

    // ==========================================
    // QUẢN LÝ NGƯỜI DÙNG
    // ==========================================

    // GET: /Admin/Users
    public async Task<IActionResult> Users(string? search, string? role, int page = 1)
    {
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

        return View(users);
    }

    // ==========================================
    // QUẢN LÝ KHO
    // ==========================================

    // GET: /Admin/Inventory
    public async Task<IActionResult> Inventory(string? search, int page = 1)
    {
        var query = _context.Khos
            .Include(k => k.MaNhacCuNavigation)
            .Include(k => k.NguoiThucHienNavigation)
            .AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(k => k.MaNhacCuNavigation.TenNhacCu.Contains(search));
        }

        var pageSize = 20;
        var inventory = await query
            .OrderByDescending(k => k.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling(await query.CountAsync() / (double)pageSize);

        return View(inventory);
    }

    // ==========================================
    // QUẢN LÝ ĐÁNH GIÁ
    // ==========================================

    // GET: /Admin/Reviews
    public async Task<IActionResult> Reviews(int? rating, int page = 1)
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

    // ==========================================
    // BÁO CÁO VÀ THỐNG KÊ
    // ==========================================

    // GET: /Admin/Reports
    public async Task<IActionResult> Reports()
    {
        // Thống kê doanh thu theo tháng (12 tháng gần nhất)
        var currentDate = DateTime.Now;
        var monthlyRevenue = new List<object>();

        for (int i = 11; i >= 0; i--)
        {
            var date = currentDate.AddMonths(-i);
            var revenue = await _context.DonHangs
                .Where(d => d.NgayDat.Year == date.Year && d.NgayDat.Month == date.Month && d.TrangThaiThanhToan == "DaThanhToan")
                .SumAsync(d => (decimal?)d.TongThanhToan) ?? 0;

            monthlyRevenue.Add(new
            {
                Month = $"{date.Month}/{date.Year}",
                Revenue = revenue
            });
        }

        // Top sản phẩm bán chạy
        var topSellingProducts = await _context.ChiTietDonHangs
            .GroupBy(c => c.MaNhacCu)
            .Select(g => new
            {
                MaNhacCu = g.Key,
                SoLuongBan = g.Sum(c => c.SoLuong),
                DoanhThu = g.Sum(c => c.SoLuong * c.DonGia)
            })
            .OrderByDescending(x => x.SoLuongBan)
            .Take(10)
            .Join(_context.NhacCus, x => x.MaNhacCu, p => p.MaNhacCu, (x, p) => new { Product = p, x.SoLuongBan, x.DoanhThu })
            .ToListAsync();

        // Thống kê theo danh mục
        var categoryStats = await _context.NhacCus
            .Include(p => p.MaDanhMucNavigation)
            .GroupBy(p => p.MaDanhMucNavigation!.TenDanhMuc)
            .Select(g => new
            {
                Category = g.Key,
                ProductCount = g.Count(),
                TotalStock = g.Sum(p => p.SoLuongTon)
            })
            .ToListAsync();

        ViewBag.MonthlyRevenue = monthlyRevenue;
        ViewBag.TopSellingProducts = topSellingProducts;
        ViewBag.CategoryStats = categoryStats;

        return View();
    }
}
