using BanNhacCu.Data;
using BanNhacCu.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize] // YÊU CẦU ĐĂNG NHẬP CHO TẤT CẢ ACTIONS
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ReviewsController> _logger;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReviewsController(
        ApplicationDbContext context,
        ILogger<ReviewsController> logger,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _logger = logger;
        _userManager = userManager;
    }

    // GET: Reviews/Create?productId=5&orderId=10
    public async Task<IActionResult> Create(int productId, int? orderId)
    {
        try
        {
            // Lấy thông tin user hiện tại
            var maNguoiDung = await GetCurrentUserIdAsync();
            if (!maNguoiDung.HasValue)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin người dùng";
                return RedirectToAction("Index", "Home", new { area = "Customer" });
            }

            // Kiểm tra sản phẩm có tồn tại không
            var product = await _context.NhacCus
                .Include(n => n.MaDanhMucNavigation)
                .FirstOrDefaultAsync(n => n.MaNhacCu == productId && n.TrangThai);

            if (product == null)
            {
                TempData["ErrorMessage"] = "Sản phẩm không tồn tại";
                return RedirectToAction("Index", "Home", new { area = "Customer" });
            }

            // Kiểm tra user đã mua sản phẩm này chưa (verified purchase)
            var hasPurchased = await HasPurchasedProductAsync(maNguoiDung.Value, productId);
            if (!hasPurchased)
            {
                TempData["ErrorMessage"] = "Bạn chưa mua sản phẩm này nên không thể đánh giá";
                return RedirectToAction("Details", "Products", new { area = "Customer", id = productId });
            }

            // Kiểm tra đã review chưa (1 user chỉ 1 review/sản phẩm)
            var existingReview = await _context.DanhGia
                .FirstOrDefaultAsync(d => d.MaNguoiDung == maNguoiDung.Value && d.MaNhacCu == productId);

            if (existingReview != null)
            {
                TempData["InfoMessage"] = "Bạn đã đánh giá sản phẩm này rồi. Bạn có thể chỉnh sửa đánh giá.";
                return RedirectToAction("Edit", new { id = existingReview.MaDanhGia });
            }

            // Truyền thông tin sản phẩm vào ViewBag
            ViewBag.Product = product;
            ViewBag.OrderId = orderId;

            return View();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Create review GET");
            TempData["ErrorMessage"] = "Có lỗi xảy ra, vui lòng thử lại";
            return RedirectToAction("Index", "Home");
        }
    }

    // POST: Reviews/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int productId, int rating, string? content)
    {
        try
        {
            // Validation
            if (rating < 1 || rating > 5)
            {
                TempData["ErrorMessage"] = "Đánh giá phải từ 1 đến 5 sao";
                return RedirectToAction("Create", new { productId });
            }

            // Lấy user ID
            var maNguoiDung = await GetCurrentUserIdAsync();
            if (!maNguoiDung.HasValue)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin người dùng";
                return RedirectToAction("Index", "Home", new { area = "Customer" });
            }

            // Kiểm tra lại user đã mua chưa
            var hasPurchased = await HasPurchasedProductAsync(maNguoiDung.Value, productId);
            if (!hasPurchased)
            {
                TempData["ErrorMessage"] = "Bạn chưa mua sản phẩm này";
                return RedirectToAction("Details", "Products", new { area = "Customer", id = productId });
            }

            // Kiểm tra đã review chưa (double check)
            var existingReview = await _context.DanhGia
                .FirstOrDefaultAsync(d => d.MaNguoiDung == maNguoiDung.Value && d.MaNhacCu == productId);

            if (existingReview != null)
            {
                TempData["ErrorMessage"] = "Bạn đã đánh giá sản phẩm này rồi";
                return RedirectToAction("Edit", new { id = existingReview.MaDanhGia });
            }

            // Tạo đánh giá mới
            var review = new DanhGium
            {
                MaNhacCu = productId,
                MaNguoiDung = maNguoiDung.Value,
                DiemDanhGia = rating,
                NoiDung = content?.Trim(),
                TrangThai = true, // Hiển thị ngay (Admin có thể ẩn sau)
                NgayTao = DateTime.Now,
                HinhAnh = null // Không có hình ảnh
            };

            _context.DanhGia.Add(review);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"✅ User {maNguoiDung} created review for product {productId}");

            TempData["SuccessMessage"] = "Cảm ơn bạn đã đánh giá sản phẩm!";
            return RedirectToAction("Details", "Products", new { area = "Customer", id = productId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating review");
            TempData["ErrorMessage"] = "Có lỗi xảy ra, vui lòng thử lại";
            return RedirectToAction("Create", new { productId });
        }
    }

    // GET: Reviews/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            // Lấy user ID
            var maNguoiDung = await GetCurrentUserIdAsync();
            if (!maNguoiDung.HasValue)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin người dùng";
                return RedirectToAction("Index", "Home", new { area = "Customer" });
            }

            // Lấy review
            var review = await _context.DanhGia
                .Include(d => d.MaNhacCuNavigation)
                .ThenInclude(n => n.MaDanhMucNavigation)
                .FirstOrDefaultAsync(d => d.MaDanhGia == id);

            if (review == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy đánh giá";
                return RedirectToAction("Index", "Home", new { area = "Customer" });
            }

            // Kiểm tra ownership: Chỉ cho sửa review của mình
            if (review.MaNguoiDung != maNguoiDung.Value)
            {
                TempData["ErrorMessage"] = "Bạn không có quyền sửa đánh giá này";
                return RedirectToAction("Details", "Products", new { area = "Customer", id = review.MaNhacCu });
            }

            // Truyền thông tin vào ViewBag
            ViewBag.Review = review;
            ViewBag.Product = review.MaNhacCuNavigation;

            return View(review);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Edit review GET");
            TempData["ErrorMessage"] = "Có lỗi xảy ra, vui lòng thử lại";
            return RedirectToAction("Index", "Home");
        }
    }

    // POST: Reviews/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, int rating, string? content)
    {
        try
        {
            // Validation
            if (rating < 1 || rating > 5)
            {
                TempData["ErrorMessage"] = "Đánh giá phải từ 1 đến 5 sao";
                return RedirectToAction("Edit", new { id });
            }

            // Lấy user ID
            var maNguoiDung = await GetCurrentUserIdAsync();
            if (!maNguoiDung.HasValue)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin người dùng";
                return RedirectToAction("Index", "Home", new { area = "Customer" });
            }

            // Lấy review
            var review = await _context.DanhGia
                .FirstOrDefaultAsync(d => d.MaDanhGia == id);

            if (review == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy đánh giá";
                return RedirectToAction("Index", "Home", new { area = "Customer" });
            }

            // Kiểm tra ownership
            if (review.MaNguoiDung != maNguoiDung.Value)
            {
                TempData["ErrorMessage"] = "Bạn không có quyền sửa đánh giá này";
                return RedirectToAction("Details", "Products", new { area = "Customer", id = review.MaNhacCu });
            }

            // Cập nhật review
            review.DiemDanhGia = rating;
            review.NoiDung = content?.Trim();
            // Không update NgayTao, TrangThai

            await _context.SaveChangesAsync();

            _logger.LogInformation($"✅ User {maNguoiDung} updated review {id}");

            TempData["SuccessMessage"] = "Đã cập nhật đánh giá thành công!";
            return RedirectToAction("Details", "Products", new { area = "Customer", id = review.MaNhacCu });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating review");
            TempData["ErrorMessage"] = "Có lỗi xảy ra, vui lòng thử lại";
            return RedirectToAction("Edit", new { id });
        }
    }

    // POST: Reviews/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            // Lấy user ID
            var maNguoiDung = await GetCurrentUserIdAsync();
            if (!maNguoiDung.HasValue)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin người dùng";
                return RedirectToAction("Index", "Home", new { area = "Customer" });
            }

            // Lấy review
            var review = await _context.DanhGia
                .FirstOrDefaultAsync(d => d.MaDanhGia == id);

            if (review == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy đánh giá";
                return RedirectToAction("Index", "Home", new { area = "Customer" });
            }

            // Kiểm tra ownership
            if (review.MaNguoiDung != maNguoiDung.Value)
            {
                TempData["ErrorMessage"] = "Bạn không có quyền xóa đánh giá này";
                return RedirectToAction("Details", "Products", new { area = "Customer", id = review.MaNhacCu });
            }

            var productId = review.MaNhacCu;

            // Hard delete (user có thể viết lại review sau)
            _context.DanhGia.Remove(review);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"✅ User {maNguoiDung} deleted review {id}");

            TempData["SuccessMessage"] = "Đã xóa đánh giá thành công!";
            return RedirectToAction("Details", "Products", new { area = "Customer", id = productId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting review");
            TempData["ErrorMessage"] = "Có lỗi xảy ra, vui lòng thử lại";
            return RedirectToAction("Index", "Home");
        }
    }

    // ==================== HELPER METHODS ====================

    /// <summary>
    /// Lấy MaNguoiDung của user hiện tại
    /// </summary>
    private async Task<int?> GetCurrentUserIdAsync()
    {
        var applicationUser = await _userManager.GetUserAsync(User);

        if (applicationUser == null)
        {
            _logger.LogWarning("❌ User not authenticated");
            return null;
        }

        if (!applicationUser.MaNguoiDung.HasValue)
        {
            _logger.LogError($"❌ User {applicationUser.Email} không có MaNguoiDung");
            return null;
        }

        return applicationUser.MaNguoiDung.Value;
    }

    /// <summary>
    /// Kiểm tra user đã mua sản phẩm này chưa (verified purchase)
    /// Chỉ đơn hàng "Đã giao" mới được tính
    /// </summary>
    private async Task<bool> HasPurchasedProductAsync(int maNguoiDung, int productId)
    {
        return await _context.ChiTietDonHangs
            .Include(c => c.MaDonHangNavigation)
            .AnyAsync(c =>
                c.MaNhacCu == productId &&
                c.MaDonHangNavigation.MaNguoiDung == maNguoiDung &&
                c.MaDonHangNavigation.TrangThaiDonHang == "DaGiao"); // Chỉ đơn đã giao
    }
}
