using BanNhacCu.Data;
using BanNhacCu.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class CategoriesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CategoriesController> _logger;

    public CategoriesController(ApplicationDbContext context, ILogger<CategoriesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: /admin/categories
    public async Task<IActionResult> Index()
    {
        var categories = await _context.DanhMucs
            .Include(d => d.NhacCus)
            .OrderByDescending(d => d.NgayTao)
            .ToListAsync();

        return View(categories);
    }

    // GET: /admin/categories/details/5
    public async Task<IActionResult> Details(int id)
    {
        var category = await _context.DanhMucs
            .Include(d => d.NhacCus.Where(n => n.TrangThai))
            .ThenInclude(n => n.DanhGia)
            .FirstOrDefaultAsync(d => d.MaDanhMuc == id);

        if (category == null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy danh mục!";
            return RedirectToAction(nameof(Index));
        }

        return View(category);
    }

    // GET: /admin/categories/create
    public IActionResult Create()
    {
        return View();
    }

    // POST: /admin/categories/create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DanhMuc model, IFormFile? HinhAnhFile)
    {
        try
        {
            // Xóa validation errors không cần thiết
            ModelState.Remove("NhacCus");
            ModelState.Remove("HinhAnhFile");

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Upload hình ảnh (nếu có)
            if (HinhAnhFile != null && HinhAnhFile.Length > 0)
            {
                var uploadResult = await UploadImage(HinhAnhFile);
                if (uploadResult.Success)
                {
                    model.HinhAnh = uploadResult.FilePath;
                }
                else
                {
                    ModelState.AddModelError("HinhAnhFile", uploadResult.ErrorMessage!);
                    return View(model);
                }
            }

            // Set default values
            model.NgayTao = DateTime.Now;
            model.TrangThai = true;

            _context.DanhMucs.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Thêm danh mục '{model.TenDanhMuc}' thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo danh mục mới");
            ModelState.AddModelError("", "Có lỗi xảy ra khi tạo danh mục. Vui lòng thử lại.");
            return View(model);
        }
    }

    // GET: /admin/categories/edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _context.DanhMucs.FindAsync(id);
        if (category == null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy danh mục!";
            return RedirectToAction(nameof(Index));
        }

        return View(category);
    }

    // POST: /admin/categories/edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DanhMuc model, IFormFile? HinhAnhFile)
    {
        if (id != model.MaDanhMuc)
        {
            TempData["ErrorMessage"] = "Dữ liệu không hợp lệ!";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            // Xóa validation errors không cần thiết
            ModelState.Remove("NhacCus");
            ModelState.Remove("HinhAnhFile");

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var existingCategory = await _context.DanhMucs.AsNoTracking().FirstOrDefaultAsync(d => d.MaDanhMuc == id);
            if (existingCategory == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy danh mục!";
                return RedirectToAction(nameof(Index));
            }

            // Upload hình ảnh mới (nếu có)
            if (HinhAnhFile != null && HinhAnhFile.Length > 0)
            {
                // Xóa hình cũ
                if (!string.IsNullOrEmpty(existingCategory.HinhAnh))
                {
                    DeleteImage(existingCategory.HinhAnh);
                }

                // Upload hình mới
                var uploadResult = await UploadImage(HinhAnhFile);
                if (uploadResult.Success)
                {
                    model.HinhAnh = uploadResult.FilePath;
                }
                else
                {
                    ModelState.AddModelError("HinhAnhFile", uploadResult.ErrorMessage!);
                    return View(model);
                }
            }
            else
            {
                // Giữ nguyên hình cũ
                model.HinhAnh = existingCategory.HinhAnh;
            }

            // Giữ nguyên NgayTao
            model.NgayTao = existingCategory.NgayTao;

            _context.Update(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Cập nhật danh mục '{model.TenDanhMuc}' thành công!";
            return RedirectToAction(nameof(Details), new { id = model.MaDanhMuc });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi cập nhật danh mục {CategoryId}", id);
            ModelState.AddModelError("", "Có lỗi xảy ra khi cập nhật danh mục. Vui lòng thử lại.");
            return View(model);
        }
    }

    // POST: /admin/categories/delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var category = await _context.DanhMucs.Include(d => d.NhacCus).FirstOrDefaultAsync(d => d.MaDanhMuc == id);
            if (category == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy danh mục!";
                return RedirectToAction(nameof(Index));
            }

            // Soft delete: Chỉ đổi trạng thái
            category.TrangThai = false;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã xóa danh mục '{category.TenDanhMuc}' (soft delete).";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xóa danh mục {CategoryId}", id);
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi xóa danh mục.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /admin/categories/restore/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(int id)
    {
        try
        {
            var category = await _context.DanhMucs.FindAsync(id);
            if (category == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy danh mục!";
                return RedirectToAction(nameof(Index));
            }

            category.TrangThai = true;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã khôi phục danh mục '{category.TenDanhMuc}'.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi khôi phục danh mục {CategoryId}", id);
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi khôi phục danh mục.";
            return RedirectToAction(nameof(Index));
        }
    }

    // Helper: Upload hình ảnh
    private async Task<(bool Success, string? FilePath, string? ErrorMessage)> UploadImage(IFormFile file)
    {
        try
        {
            // Validate file type
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
            {
                return (false, null, "Chỉ chấp nhận file ảnh JPG, PNG, GIF.");
            }

            // Validate file size (max 5MB)
            if (file.Length > 5 * 1024 * 1024)
            {
                return (false, null, "Kích thước file không được vượt quá 5MB.");
            }

            // Tạo tên file unique
            var fileName = $"{Guid.NewGuid()}{extension}";
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "categories");

            // Tạo thư mục nếu chưa tồn tại
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var filePath = Path.Combine(uploadsFolder, fileName);

            // Save file
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return (true, $"/images/categories/{fileName}", null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi upload hình ảnh");
            return (false, null, "Có lỗi xảy ra khi upload hình ảnh.");
        }
    }

    // Helper: Xóa hình ảnh
    private void DeleteImage(string imagePath)
    {
        try
        {
            if (string.IsNullOrEmpty(imagePath)) return;

            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", imagePath.TrimStart('/'));

            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xóa hình ảnh {ImagePath}", imagePath);
        }
    }
}
