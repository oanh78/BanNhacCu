using BanNhacCu.Data;
using BanNhacCu.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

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

    // GET: /admin/reviews
    public async Task<IActionResult> Index(int? rating, bool? status, string? search, int page = 1)
    {
        // Statistics
        var totalReviews = await _context.DanhGia.CountAsync();
        var approvedReviews = await _context.DanhGia.CountAsync(d => d.TrangThai);
        var hiddenReviews = await _context.DanhGia.CountAsync(d => !d.TrangThai);
        var avgRating = await _context.DanhGia.AverageAsync(d => (double?)d.DiemDanhGia) ?? 0;

        ViewBag.TotalReviews = totalReviews;
        ViewBag.ApprovedReviews = approvedReviews;
        ViewBag.HiddenReviews = hiddenReviews;
        ViewBag.AvgRating = Math.Round(avgRating, 1);

        // Query
        var query = _context.DanhGia
            .Include(d => d.MaNhacCuNavigation)
            .Include(d => d.MaNguoiDungNavigation)
            .AsQueryable();

        if (rating.HasValue)
        {
            query = query.Where(d => d.DiemDanhGia == rating.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(d => d.TrangThai == status.Value);
        }

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(d => d.MaNhacCuNavigation.TenNhacCu.Contains(search) ||
                                    d.MaNguoiDungNavigation.HoTen.Contains(search) ||
                                    d.NoiDung.Contains(search));
        }

        var pageSize = 20;
        var reviews = await query
            .OrderByDescending(d => d.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling(await query.CountAsync() / (double)pageSize);
        ViewBag.Rating = rating;
        ViewBag.Status = status;
        ViewBag.Search = search;

        return View(reviews);
    }

    // GET: /admin/reviews/edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var review = await _context.DanhGia
            .Include(d => d.MaNhacCuNavigation)
            .Include(d => d.MaNguoiDungNavigation)
            .FirstOrDefaultAsync(d => d.MaDanhGia == id);

        if (review == null) return NotFound();

        return View(review);
    }

    // POST: /admin/reviews/edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DanhGium model)
    {
        if (id != model.MaDanhGia) return BadRequest();

        var existing = await _context.DanhGia.AsNoTracking().FirstOrDefaultAsync(d => d.MaDanhGia == id);
        if (existing == null) return NotFound();

        ModelState.Remove("MaNhacCuNavigation");
        ModelState.Remove("MaNguoiDungNavigation");

        if (!ModelState.IsValid) return View(model);

        model.MaNhacCu = existing.MaNhacCu;
        model.MaNguoiDung = existing.MaNguoiDung;
        model.NgayTao = existing.NgayTao;

        _context.Update(model);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Cập nhật đánh giá thành công!";
        return RedirectToAction(nameof(Index));
    }

    // GET: /admin/reviews/details/5
    public async Task<IActionResult> Details(int id)
    {
        var review = await _context.DanhGia
            .Include(d => d.MaNhacCuNavigation)
            .Include(d => d.MaNguoiDungNavigation)
            .FirstOrDefaultAsync(d => d.MaDanhGia == id);

        if (review == null) return NotFound();

        return View(review);
    }

    // POST: /admin/reviews/approve/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var review = await _context.DanhGia.FindAsync(id);
        if (review == null) return NotFound();

        review.TrangThai = true;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Đã duyệt đánh giá!";
        return RedirectToAction(nameof(Index));
    }

    // POST: /admin/reviews/hide/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Hide(int id)
    {
        var review = await _context.DanhGia.FindAsync(id);
        if (review == null) return NotFound();

        review.TrangThai = false;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Đã ẩn đánh giá!";
        return RedirectToAction(nameof(Index));
    }

    // POST: /admin/reviews/delete/5 (Hard delete)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var review = await _context.DanhGia.FindAsync(id);
        if (review == null) return NotFound();

        _context.DanhGia.Remove(review);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Đã xóa vĩnh viễn đánh giá!";
        return RedirectToAction(nameof(Index));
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

        // Inventory Reports
        var lowStockProducts = await _context.NhacCus
            .Include(n => n.MaDanhMucNavigation)
            .Where(n => n.TrangThai && n.SoLuongTon > 0 && n.SoLuongTon < 10)
            .OrderBy(n => n.SoLuongTon)
            .ToListAsync();

        var outOfStockProducts = await _context.NhacCus
            .Include(n => n.MaDanhMucNavigation)
            .Where(n => n.TrangThai && n.SoLuongTon == 0)
            .ToListAsync();

        var stockByCategory = await _context.NhacCus
            .Include(n => n.MaDanhMucNavigation)
            .Where(n => n.TrangThai)
            .GroupBy(n => n.MaDanhMucNavigation)
            .Select(g => new
            {
                Category = g.Key,
                ProductCount = g.Count(),
                TotalStock = g.Sum(n => n.SoLuongTon),
                LowStockCount = g.Count(n => n.SoLuongTon < 10),
                OutOfStockCount = g.Count(n => n.SoLuongTon == 0)
            })
            .OrderByDescending(x => x.TotalStock)
            .ToListAsync();

        ViewBag.LowStockProducts = lowStockProducts;
        ViewBag.OutOfStockProducts = outOfStockProducts;
        ViewBag.StockByCategory = stockByCategory;

        // Product Performance - Slow Movers (không bán hoặc bán ít)
        var allProductIds = topProducts.Select(p => p.Product.MaNhacCu).ToList();
        var slowMovers = await _context.NhacCus
            .Include(n => n.MaDanhMucNavigation)
            .Where(n => n.TrangThai && !allProductIds.Contains(n.MaNhacCu))
            .OrderBy(n => n.LuotXem)
            .Take(10)
            .ToListAsync();

        ViewBag.SlowMovers = slowMovers;

        return View();
    }

    // Export to Excel
    public async Task<IActionResult> ExportExcel()
    {
        using var package = new ExcelPackage();

        // Sheet 1: Revenue Stats
        var sheet1 = package.Workbook.Worksheets.Add("Doanh thu");
        sheet1.Cells["A1"].Value = "BÁO CÁO DOANH THU";
        sheet1.Cells["A1:D1"].Merge = true;
        sheet1.Cells["A1"].Style.Font.Bold = true;
        sheet1.Cells["A1"].Style.Font.Size = 16;

        var today = DateTime.Today;
        var allOrders = await _context.DonHangs.Where(d => d.TrangThaiDonHang != "DaHuy").ToListAsync();

        sheet1.Cells["A3"].Value = "Kỳ";
        sheet1.Cells["B3"].Value = "Số đơn";
        sheet1.Cells["C3"].Value = "Doanh thu";
        sheet1.Cells["A3:C3"].Style.Font.Bold = true;

        sheet1.Cells["A4"].Value = "Hôm nay";
        sheet1.Cells["B4"].Value = allOrders.Count(o => o.NgayDat.Date == today);
        sheet1.Cells["C4"].Value = allOrders.Where(o => o.NgayDat.Date == today).Sum(o => o.TongThanhToan);

        // Sheet 2: Top Products
        var sheet2 = package.Workbook.Worksheets.Add("Top sản phẩm");
        sheet2.Cells["A1"].Value = "TOP 10 SẢN PHẨM BÁN CHẠY";
        sheet2.Cells["A1:D1"].Merge = true;
        sheet2.Cells["A1"].Style.Font.Bold = true;

        // Sheet 3: Inventory
        var sheet3 = package.Workbook.Worksheets.Add("Tồn kho");
        var lowStock = await _context.NhacCus.Where(n => n.TrangThai && n.SoLuongTon < 10).ToListAsync();
        sheet3.Cells["A1"].Value = "SẢN PHẨM SẮP HẾT";
        sheet3.Cells["A1"].Style.Font.Bold = true;
        sheet3.Cells["A2"].Value = "Sản phẩm";
        sheet3.Cells["B2"].Value = "Tồn kho";
        int row = 3;
        foreach (var p in lowStock)
        {
            sheet3.Cells[$"A{row}"].Value = p.TenNhacCu;
            sheet3.Cells[$"B{row}"].Value = p.SoLuongTon;
            row++;
        }

        var stream = new MemoryStream(package.GetAsByteArray());
        return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"BaoCao_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
    }

    // Export to PDF
    public async Task<IActionResult> ExportPDF()
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var today = DateTime.Today;
        var allOrders = await _context.DonHangs.Where(d => d.TrangThaiDonHang != "DaHuy").ToListAsync();
        var todayRevenue = allOrders.Where(o => o.NgayDat.Date == today).Sum(o => o.TongThanhToan);
        var todayOrders = allOrders.Count(o => o.NgayDat.Date == today);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(12));

                page.Header()
                    .Text("BÁO CÁO & THỐNG KÊ")
                    .SemiBold().FontSize(20).FontColor(Colors.Blue.Medium);

                page.Content()
                    .PaddingVertical(1, Unit.Centimetre)
                    .Column(x =>
                    {
                        x.Item().Text($"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(10);
                        x.Item().PaddingTop(0.5f, Unit.Centimetre).Text("DOANH THU HÔM NAY").SemiBold().FontSize(16);
                        x.Item().Text($"Số đơn: {todayOrders}");
                        x.Item().Text($"Doanh thu: {todayRevenue:N0} đ").FontColor(Colors.Green.Medium);
                    });

                page.Footer()
                    .AlignCenter()
                    .Text(x =>
                    {
                        x.Span("Trang ");
                        x.CurrentPageNumber();
                    });
            });
        });

        var pdfBytes = document.GeneratePdf();
        return File(pdfBytes, "application/pdf", $"BaoCao_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
    }
}
