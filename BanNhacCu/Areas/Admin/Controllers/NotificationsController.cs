using BanNhacCu.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class NotificationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public NotificationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /admin/notifications - Lấy notifications count cho badge
    [HttpGet]
    public async Task<IActionResult> GetCount()
    {
        var pendingOrders = await _context.DonHangs.CountAsync(o => o.TrangThaiDonHang == "ChoXacNhan");
        var lowStockProducts = await _context.NhacCus.CountAsync(p => p.TrangThai && p.SoLuongTon < 10);
        var recentReviews = await _context.DanhGia.CountAsync(dg => dg.NgayTao >= DateTime.Now.AddDays(-7));

        var total = pendingOrders + lowStockProducts + recentReviews;

        return Json(new { total, pendingOrders, lowStockProducts, recentReviews });
    }

    // Partial View: Dropdown content
    public async Task<IActionResult> List()
    {
        var notifications = new List<NotificationItem>();

        // 1. Đơn hàng chờ xác nhận (top 5)
        var pendingOrders = await _context.DonHangs
            .Where(o => o.TrangThaiDonHang == "ChoXacNhan")
            .OrderByDescending(o => o.NgayDat)
            .Take(5)
            .Select(o => new NotificationItem
            {
                Type = "order",
                Icon = "fa-shopping-cart",
                IconColor = "warning",
                Title = $"Đơn hàng mới #{o.MaDonHangCode}",
                Message = $"Khách hàng: {o.TenNguoiNhan}",
                Time = o.NgayDat,
                Url = $"/admin/orders/details/{o.MaDonHang}"
            })
            .ToListAsync();

        notifications.AddRange(pendingOrders);

        // 2. Sản phẩm sắp hết hàng (top 5)
        var lowStockProducts = await _context.NhacCus
            .Where(p => p.TrangThai && p.SoLuongTon < 10)
            .OrderBy(p => p.SoLuongTon)
            .Take(5)
            .Select(p => new NotificationItem
            {
                Type = "stock",
                Icon = "fa-exclamation-triangle",
                IconColor = "danger",
                Title = "Sản phẩm sắp hết hàng",
                Message = $"{p.TenNhacCu} (Còn {p.SoLuongTon})",
                Time = DateTime.Now,
                Url = $"/admin/products/details/{p.MaNhacCu}"
            })
            .ToListAsync();

        notifications.AddRange(lowStockProducts);

        // 3. Đánh giá mới (7 ngày gần nhất, top 5)
        var recentReviews = await _context.DanhGia
            .Include(dg => dg.MaNhacCuNavigation)
            .Include(dg => dg.MaNguoiDungNavigation)
            .Where(dg => dg.NgayTao >= DateTime.Now.AddDays(-7))
            .OrderByDescending(dg => dg.NgayTao)
            .Take(5)
            .Select(dg => new NotificationItem
            {
                Type = "review",
                Icon = "fa-star",
                IconColor = "info",
                Title = "Đánh giá mới",
                Message = $"{dg.MaNguoiDungNavigation!.HoTen} đánh giá {dg.DiemDanhGia}⭐",
                Time = dg.NgayTao,
                Url = $"/admin/products/details/{dg.MaNhacCu}"
            })
            .ToListAsync();

        notifications.AddRange(recentReviews);

        // Sắp xếp theo thời gian giảm dần
        notifications = notifications.OrderByDescending(n => n.Time).Take(15).ToList();

        return PartialView("_NotificationsList", notifications);
    }
}

/// <summary>
/// Model đơn giản cho notification item
/// </summary>
public class NotificationItem
{
    public string Type { get; set; } = null!;
    public string Icon { get; set; } = null!;
    public string IconColor { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string Message { get; set; } = null!;
    public DateTime Time { get; set; }
    public string Url { get; set; } = null!;
}
