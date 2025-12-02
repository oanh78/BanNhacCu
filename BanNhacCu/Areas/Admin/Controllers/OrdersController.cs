using BanNhacCu.Data;
using BanNhacCu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class OrdersController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<OrdersController> _logger;
    private readonly InvoiceService _invoiceService;

    public OrdersController(ApplicationDbContext context, ILogger<OrdersController> logger, InvoiceService invoiceService)
    {
        _context = context;
        _logger = logger;
        _invoiceService = invoiceService;
    }

    // GET: /admin/orders
    public async Task<IActionResult> Index(string? status, DateTime? fromDate, DateTime? toDate, string? search, int page = 1)
    {
        var query = _context.DonHangs
            .Include(d => d.MaNguoiDungNavigation)
            .AsQueryable();

        // Filter by status
        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(d => d.TrangThaiDonHang == status);
        }

        // Filter by date range
        if (fromDate.HasValue)
        {
            query = query.Where(d => d.NgayDat >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            var toDateEnd = toDate.Value.AddDays(1).AddSeconds(-1);
            query = query.Where(d => d.NgayDat <= toDateEnd);
        }

        // Search by order code or customer name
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

        // Calculate statistics
        var allOrders = await _context.DonHangs.ToListAsync();

        ViewBag.TotalOrders = allOrders.Count;
        ViewBag.PendingOrders = allOrders.Count(o => o.TrangThaiDonHang == "ChoXacNhan");
        ViewBag.ConfirmedOrders = allOrders.Count(o => o.TrangThaiDonHang == "DaXacNhan");
        ViewBag.CompletedOrders = allOrders.Count(o => o.TrangThaiDonHang == "DaGiao");

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling(await query.CountAsync() / (double)pageSize);
        ViewBag.Status = status;
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        ViewBag.Search = search;

        return View(orders);
    }

    // GET: /admin/orders/details/5
    public async Task<IActionResult> Details(int id)
    {
        var order = await _context.DonHangs
            .Include(d => d.MaNguoiDungNavigation)
            .Include(d => d.ChiTietDonHangs)
            .ThenInclude(c => c.MaNhacCuNavigation)
            .FirstOrDefaultAsync(d => d.MaDonHang == id);

        if (order == null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy đơn hàng!";
            return RedirectToAction(nameof(Index));
        }

        return View(order);
    }

    // POST: /admin/orders/update-status
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string newStatus)
    {
        try
        {
            var order = await _context.DonHangs.FindAsync(id);
            if (order == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy đơn hàng!";
                return RedirectToAction(nameof(Index));
            }

            // Validate status transition
            var validStatuses = new[] { "ChoXacNhan", "DaXacNhan", "DangGiao", "DaGiao", "DaHuy" };
            if (!validStatuses.Contains(newStatus))
            {
                TempData["ErrorMessage"] = "Trạng thái không hợp lệ!";
                return RedirectToAction(nameof(Details), new { id });
            }

            var oldStatus = order.TrangThaiDonHang;
            order.TrangThaiDonHang = newStatus;
            order.NgayCapNhat = DateTime.Now;

            // Auto update payment status when order is completed
            if (newStatus == "DaGiao" && order.TrangThaiThanhToan == "ChuaThanhToan")
            {
                order.TrangThaiThanhToan = "DaThanhToan";
            }

            await _context.SaveChangesAsync();

            var statusName = GetStatusName(newStatus);
            TempData["SuccessMessage"] = $"Cập nhật trạng thái đơn hàng #{order.MaDonHangCode} từ '{GetStatusName(oldStatus)}' → '{statusName}' thành công!";

            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi cập nhật trạng thái đơn hàng {OrderId}", id);
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi cập nhật trạng thái.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    // POST: /admin/orders/confirm/5 - Quick confirm
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(int id)
    {
        return await UpdateStatus(id, "DaXacNhan");
    }

    // POST: /admin/orders/ship/5 - Mark as shipping
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ship(int id)
    {
        return await UpdateStatus(id, "DangGiao");
    }

    // POST: /admin/orders/complete/5 - Mark as delivered
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id)
    {
        return await UpdateStatus(id, "DaGiao");
    }

    // POST: /admin/orders/cancel/5 - Cancel order
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        return await UpdateStatus(id, "DaHuy");
    }

    // GET: /admin/orders/create
    public async Task<IActionResult> Create()
    {
        ViewBag.Customers = await _context.NguoiDungs
            .Where(u => u.VaiTro == "KhachHang")
            .OrderBy(u => u.HoTen)
            .ToListAsync();

        ViewBag.Products = await _context.NhacCus
            .Include(p => p.MaDanhMucNavigation)
            .Where(p => p.TrangThai && p.SoLuongTon > 0)
            .OrderBy(p => p.TenNhacCu)
            .ToListAsync();

        return View();
    }

    // POST: /admin/orders/create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int MaNguoiDung, string TenNguoiNhan, string SoDienThoaiNhan,
        string DiaChiGiaoHang, string PhuongThucThanhToan, decimal PhiVanChuyen, string? GhiChu,
        List<int> ProductIds, List<int> Quantities)
    {
        try
        {
            if (ProductIds == null || !ProductIds.Any() || Quantities == null || ProductIds.Count != Quantities.Count)
            {
                TempData["ErrorMessage"] = "Vui lòng chọn ít nhất một sản phẩm!";
                ViewBag.Customers = await _context.NguoiDungs.Where(u => u.VaiTro == "KhachHang").ToListAsync();
                ViewBag.Products = await _context.NhacCus.Where(p => p.TrangThai && p.SoLuongTon > 0).ToListAsync();
                return View();
            }

            // Generate unique order code
            var orderCode = "DH" + DateTime.Now.ToString("yyyyMMdd") + new Random().Next(1000, 9999);

            // Create order
            var order = new Models.DonHang
            {
                MaNguoiDung = MaNguoiDung,
                MaDonHangCode = orderCode,
                TenNguoiNhan = TenNguoiNhan,
                SoDienThoaiNhan = SoDienThoaiNhan,
                DiaChiGiaoHang = DiaChiGiaoHang,
                PhuongThucThanhToan = PhuongThucThanhToan,
                PhiVanChuyen = PhiVanChuyen,
                GhiChu = GhiChu,
                TrangThaiThanhToan = "ChuaThanhToan",
                TrangThaiDonHang = "ChoXacNhan",
                NgayDat = DateTime.Now,
                TongTien = 0,
                TongThanhToan = 0
            };

            _context.DonHangs.Add(order);
            await _context.SaveChangesAsync();

            // Add order items
            decimal tongTien = 0;
            for (int i = 0; i < ProductIds.Count; i++)
            {
                var product = await _context.NhacCus.FindAsync(ProductIds[i]);
                if (product != null && Quantities[i] > 0)
                {
                    var donGia = product.GiaKhuyenMai ?? product.Gia;
                    var thanhTien = donGia * Quantities[i];

                    var chiTiet = new Models.ChiTietDonHang
                    {
                        MaDonHang = order.MaDonHang,
                        MaNhacCu = product.MaNhacCu,
                        TenNhacCu = product.TenNhacCu,
                        SoLuong = Quantities[i],
                        DonGia = donGia,
                        ThanhTien = thanhTien
                    };

                    _context.ChiTietDonHangs.Add(chiTiet);
                    tongTien += thanhTien;

                    // Update stock
                    product.SoLuongTon -= Quantities[i];
                }
            }

            // Update order total
            order.TongTien = tongTien;
            order.TongThanhToan = tongTien + PhiVanChuyen;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Tạo đơn hàng #{orderCode} thành công!";
            return RedirectToAction(nameof(Details), new { id = order.MaDonHang });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo đơn hàng mới");
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi tạo đơn hàng. Vui lòng thử lại.";
            ViewBag.Customers = await _context.NguoiDungs.Where(u => u.VaiTro == "KhachHang").ToListAsync();
            ViewBag.Products = await _context.NhacCus.Where(p => p.TrangThai && p.SoLuongTon > 0).ToListAsync();
            return View();
        }
    }

    // GET: /admin/orders/edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var order = await _context.DonHangs
            .Include(d => d.MaNguoiDungNavigation)
            .Include(d => d.ChiTietDonHangs)
            .FirstOrDefaultAsync(d => d.MaDonHang == id);

        if (order == null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy đơn hàng!";
            return RedirectToAction(nameof(Index));
        }

        // Chỉ cho phép edit đơn chưa giao/hủy
        if (order.TrangThaiDonHang == "DaGiao" || order.TrangThaiDonHang == "DaHuy")
        {
            TempData["ErrorMessage"] = "Không thể sửa đơn hàng đã hoàn thành hoặc đã hủy!";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(order);
    }

    // POST: /admin/orders/edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string TenNguoiNhan, string SoDienThoaiNhan,
        string DiaChiGiaoHang, string? GhiChu, decimal PhiVanChuyen)
    {
        try
        {
            var order = await _context.DonHangs.FindAsync(id);
            if (order == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy đơn hàng!";
                return RedirectToAction(nameof(Index));
            }

            // Chỉ cho phép edit đơn chưa giao/hủy
            if (order.TrangThaiDonHang == "DaGiao" || order.TrangThaiDonHang == "DaHuy")
            {
                TempData["ErrorMessage"] = "Không thể sửa đơn hàng đã hoàn thành hoặc đã hủy!";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Update thông tin giao hàng
            order.TenNguoiNhan = TenNguoiNhan;
            order.SoDienThoaiNhan = SoDienThoaiNhan;
            order.DiaChiGiaoHang = DiaChiGiaoHang;
            order.GhiChu = GhiChu;
            order.PhiVanChuyen = PhiVanChuyen;
            order.TongThanhToan = order.TongTien + PhiVanChuyen;
            order.NgayCapNhat = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Cập nhật đơn hàng #{order.MaDonHangCode} thành công!";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi cập nhật đơn hàng {OrderId}", id);
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi cập nhật đơn hàng.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    // GET: /admin/orders/export-invoice/5 - Export invoice to PDF
    public async Task<IActionResult> ExportInvoice(int id)
    {
        try
        {
            var order = await _context.DonHangs
                .Include(d => d.MaNguoiDungNavigation)
                .Include(d => d.ChiTietDonHangs)
                .ThenInclude(c => c.MaNhacCuNavigation)
                .FirstOrDefaultAsync(d => d.MaDonHang == id);

            if (order == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy đơn hàng!";
                return RedirectToAction(nameof(Index));
            }

            // Generate PDF
            var pdfBytes = _invoiceService.GenerateInvoicePdf(order);

            // Return PDF file
            var fileName = $"HoaDon_{order.MaDonHangCode}_{DateTime.Now:yyyyMMddHHmmss}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xuất hóa đơn PDF cho đơn hàng {OrderId}", id);
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi xuất hóa đơn PDF.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    // Helper: Get status display name
    private string GetStatusName(string status)
    {
        return status switch
        {
            "ChoXacNhan" => "Chờ xác nhận",
            "DaXacNhan" => "Đã xác nhận",
            "DangGiao" => "Đang giao",
            "DaGiao" => "Đã giao",
            "DaHuy" => "Đã hủy",
            _ => status
        };
    }
}
