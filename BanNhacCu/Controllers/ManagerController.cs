using BanNhacCu.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Controllers;

/// <summary>
/// Controller cho NhanVien - quản lý kho, đơn hàng
/// Yêu cầu role "Admin" HOẶC "NhanVien"
/// </summary>
[Authorize(Roles = "Admin,NhanVien")] // Admin HOẶC NhanVien đều truy cập được
public class ManagerController : Controller
{
    private readonly ApplicationDbContext _context;

    public ManagerController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /Manager/Inventory
    public async Task<IActionResult> Inventory()
    {
        var products = await _context.NhacCus
            .Include(n => n.MaDanhMucNavigation)
            .Where(n => n.TrangThai)
            .OrderBy(n => n.SoLuongTon)
            .ToListAsync();

        return View(products);
    }

    // GET: /Manager/ProcessOrder/{id}
    public async Task<IActionResult> ProcessOrder(int id)
    {
        var order = await _context.DonHangs
            .Include(d => d.MaNguoiDungNavigation)
            .Include(d => d.ChiTietDonHangs)
                .ThenInclude(ct => ct.MaNhacCuNavigation)
            .FirstOrDefaultAsync(d => d.MaDonHang == id);

        if (order == null)
        {
            return NotFound();
        }

        return View(order);
    }

    // POST: /Manager/UpdateOrderStatus
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(int orderId, string status)
    {
        var order = await _context.DonHangs.FindAsync(orderId);
        if (order == null)
        {
            return NotFound();
        }

        order.TrangThaiDonHang = status;
        order.NgayCapNhat = DateTime.Now;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Đã cập nhật trạng thái đơn hàng #{orderId}";
        return RedirectToAction(nameof(ProcessOrder), new { id = orderId });
    }
}
