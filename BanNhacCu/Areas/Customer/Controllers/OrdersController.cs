using BanNhacCu.Data;
using BanNhacCu.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize] // Chỉ user đã đăng nhập mới xem được đơn hàng
public class OrdersController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        ILogger<OrdersController> logger)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }

    // GET: Orders/Index - Danh sách đơn hàng của user
    public async Task<IActionResult> Index()
    {
        var applicationUser = await _userManager.GetUserAsync(User);
        if (applicationUser == null || !applicationUser.MaNguoiDung.HasValue)
        {
            TempData["ErrorMessage"] = "Không tìm thấy thông tin người dùng";
            return RedirectToAction("Index", "Home");
        }

        var maNguoiDung = applicationUser.MaNguoiDung.Value;

        // Lấy tất cả đơn hàng của user, sắp xếp mới nhất trước
        var orders = await _context.DonHangs
            .Where(d => d.MaNguoiDung == maNguoiDung)
            .OrderByDescending(d => d.NgayDat)
            .ToListAsync();

        return View(orders);
    }

    // GET: Orders/Details/5 - Chi tiết đơn hàng
    public async Task<IActionResult> Details(int id)
    {
        var applicationUser = await _userManager.GetUserAsync(User);
        if (applicationUser == null || !applicationUser.MaNguoiDung.HasValue)
        {
            TempData["ErrorMessage"] = "Không tìm thấy thông tin người dùng";
            return RedirectToAction("Index", "Home");
        }

        var maNguoiDung = applicationUser.MaNguoiDung.Value;

        // Lấy đơn hàng VÀ verify ownership
        var order = await _context.DonHangs
            .Include(d => d.ChiTietDonHangs)
            .ThenInclude(c => c.MaNhacCuNavigation)
            .FirstOrDefaultAsync(d => d.MaDonHang == id && d.MaNguoiDung == maNguoiDung);

        if (order == null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy đơn hàng";
            return RedirectToAction("Index");
        }

        return View(order);
    }

    // POST: Orders/Cancel/5 - Hủy đơn hàng
    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var applicationUser = await _userManager.GetUserAsync(User);
        if (applicationUser == null || !applicationUser.MaNguoiDung.HasValue)
        {
            return Json(new { success = false, message = "Không tìm thấy thông tin người dùng" });
        }

        var maNguoiDung = applicationUser.MaNguoiDung.Value;

        // Lấy đơn hàng VÀ verify ownership
        var order = await _context.DonHangs
            .Include(d => d.ChiTietDonHangs)
            .ThenInclude(c => c.MaNhacCuNavigation)
            .FirstOrDefaultAsync(d => d.MaDonHang == id && d.MaNguoiDung == maNguoiDung);

        if (order == null)
        {
            return Json(new { success = false, message = "Không tìm thấy đơn hàng" });
        }

        // Chỉ cho phép hủy đơn hàng đang "Chờ xác nhận"
        if (order.TrangThaiDonHang != "ChoXacNhan")
        {
            return Json(new { success = false, message = "Không thể hủy đơn hàng này. Vui lòng liên hệ hotline." });
        }

        try
        {
            // Cập nhật trạng thái đơn hàng
            order.TrangThaiDonHang = "DaHuy";
            order.NgayCapNhat = DateTime.Now;

            // Hoàn trả số lượng tồn kho
            foreach (var chiTiet in order.ChiTietDonHangs)
            {
                chiTiet.MaNhacCuNavigation.SoLuongTon += chiTiet.SoLuong;
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation($"✅ User {applicationUser.Email} đã hủy đơn hàng {order.MaDonHangCode}");

            return Json(new { success = true, message = "Đã hủy đơn hàng thành công" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error canceling order");
            return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại." });
        }
    }
}
