using BanNhacCu.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.ViewComponents;

public class NotificationsViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _context;

    public NotificationsViewComponent(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IViewComponentResult> InvokeAsync()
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

        // Sắp xếp theo thời gian giảm dần, lấy 15 notifications mới nhất
        notifications = notifications.OrderByDescending(n => n.Time).Take(15).ToList();

        // Pass total count to ViewBag for badge
        ViewBag.TotalNotifications = notifications.Count;

        return View(notifications);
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
