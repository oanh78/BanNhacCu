using BanNhacCu.Data;
using BanNhacCu.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ProductsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(ApplicationDbContext context, ILogger<ProductsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: /admin/products
    public async Task<IActionResult> Index(string? search, int? categoryId, int page = 1)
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

    // GET: /admin/products/details/5
    public async Task<IActionResult> Details(int id)
    {
        var product = await _context.NhacCus
            .Include(p => p.MaDanhMucNavigation)
            .Include(p => p.DanhGia).ThenInclude(d => d.MaNguoiDungNavigation)
            .Include(p => p.Khos).ThenInclude(k => k.NguoiThucHienNavigation)
            .FirstOrDefaultAsync(p => p.MaNhacCu == id);

        if (product == null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy sản phẩm!";
            return RedirectToAction(nameof(Index));
        }

        return View(product);
    }

    // GET: /admin/products/create
    public async Task<IActionResult> Create()
    {
        ViewBag.Categories = await _context.DanhMucs
            .Where(d => d.TrangThai)
            .OrderBy(d => d.TenDanhMuc)
            .ToListAsync();

        return View();
    }

    // POST: /admin/products/create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(NhacCu model, IFormFile? HinhAnhFile)
    {
        try
        {
            // Xóa validation errors không cần thiết
            ModelState.Remove("MaDanhMucNavigation");
            ModelState.Remove("ChiTietDonHangs");
            ModelState.Remove("ChiTietGioHangs");
            ModelState.Remove("DanhGia");
            ModelState.Remove("Khos");
            ModelState.Remove("HinhAnhFile");

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _context.DanhMucs.Where(d => d.TrangThai).ToListAsync();
                return View(model);
            }

            // Upload hình ảnh
            if (HinhAnhFile != null && HinhAnhFile.Length > 0)
            {
                var uploadResult = await UploadImage(HinhAnhFile);
                if (uploadResult.Success)
                {
                    model.HinhAnhChinh = uploadResult.FilePath;
                }
                else
                {
                    ModelState.AddModelError("HinhAnhFile", uploadResult.ErrorMessage!);
                    ViewBag.Categories = await _context.DanhMucs.Where(d => d.TrangThai).ToListAsync();
                    return View(model);
                }
            }

            // Set default values
            model.NgayTao = DateTime.Now;
            model.LuotXem = 0;
            model.TrangThai = true;

            _context.NhacCus.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Thêm sản phẩm '{model.TenNhacCu}' thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo sản phẩm mới");
            ModelState.AddModelError("", "Có lỗi xảy ra khi tạo sản phẩm. Vui lòng thử lại.");
            ViewBag.Categories = await _context.DanhMucs.Where(d => d.TrangThai).ToListAsync();
            return View(model);
        }
    }

    // GET: /admin/products/edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _context.NhacCus.FindAsync(id);
        if (product == null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy sản phẩm!";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Categories = await _context.DanhMucs
            .Where(d => d.TrangThai)
            .OrderBy(d => d.TenDanhMuc)
            .ToListAsync();

        return View(product);
    }

    // POST: /admin/products/edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, NhacCu model, IFormFile? HinhAnhFile)
    {
        if (id != model.MaNhacCu)
        {
            TempData["ErrorMessage"] = "Dữ liệu không hợp lệ!";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            // Xóa validation errors không cần thiết
            ModelState.Remove("MaDanhMucNavigation");
            ModelState.Remove("ChiTietDonHangs");
            ModelState.Remove("ChiTietGioHangs");
            ModelState.Remove("DanhGia");
            ModelState.Remove("Khos");
            ModelState.Remove("HinhAnhFile");

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _context.DanhMucs.Where(d => d.TrangThai).ToListAsync();
                return View(model);
            }

            var existingProduct = await _context.NhacCus.AsNoTracking().FirstOrDefaultAsync(p => p.MaNhacCu == id);
            if (existingProduct == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy sản phẩm!";
                return RedirectToAction(nameof(Index));
            }

            // Upload hình ảnh mới (nếu có)
            if (HinhAnhFile != null && HinhAnhFile.Length > 0)
            {
                // Xóa hình cũ
                if (!string.IsNullOrEmpty(existingProduct.HinhAnhChinh))
                {
                    DeleteImage(existingProduct.HinhAnhChinh);
                }

                // Upload hình mới
                var uploadResult = await UploadImage(HinhAnhFile);
                if (uploadResult.Success)
                {
                    model.HinhAnhChinh = uploadResult.FilePath;
                }
                else
                {
                    ModelState.AddModelError("HinhAnhFile", uploadResult.ErrorMessage!);
                    ViewBag.Categories = await _context.DanhMucs.Where(d => d.TrangThai).ToListAsync();
                    return View(model);
                }
            }
            else
            {
                // Giữ nguyên hình cũ
                model.HinhAnhChinh = existingProduct.HinhAnhChinh;
            }

            // Giữ nguyên các giá trị không được edit
            model.NgayTao = existingProduct.NgayTao;
            model.LuotXem = existingProduct.LuotXem;
            model.NgayCapNhat = DateTime.Now;

            _context.Update(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Cập nhật sản phẩm '{model.TenNhacCu}' thành công!";
            return RedirectToAction(nameof(Details), new { id = model.MaNhacCu });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi cập nhật sản phẩm {ProductId}", id);
            ModelState.AddModelError("", "Có lỗi xảy ra khi cập nhật sản phẩm. Vui lòng thử lại.");
            ViewBag.Categories = await _context.DanhMucs.Where(d => d.TrangThai).ToListAsync();
            return View(model);
        }
    }

    // POST: /admin/products/delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var product = await _context.NhacCus.FindAsync(id);
            if (product == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy sản phẩm!";
                return RedirectToAction(nameof(Index));
            }

            // Soft delete: Chỉ đổi trạng thái, không xóa thật
            product.TrangThai = false;
            product.NgayCapNhat = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã xóa sản phẩm '{product.TenNhacCu}' (soft delete).";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xóa sản phẩm {ProductId}", id);
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi xóa sản phẩm.";
            return RedirectToAction(nameof(Index));
        }
    }

    // POST: /admin/products/restore/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(int id)
    {
        try
        {
            var product = await _context.NhacCus.FindAsync(id);
            if (product == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy sản phẩm!";
                return RedirectToAction(nameof(Index));
            }

            product.TrangThai = true;
            product.NgayCapNhat = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã khôi phục sản phẩm '{product.TenNhacCu}'.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi khôi phục sản phẩm {ProductId}", id);
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi khôi phục sản phẩm.";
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
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");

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

            return (true, $"/images/products/{fileName}", null);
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
