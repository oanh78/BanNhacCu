using BanNhacCu.Data;
using BanNhacCu.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BanNhacCu.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class InventoryController : Controller
{
    private readonly ApplicationDbContext _context;

    public InventoryController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /admin/inventory
    public async Task<IActionResult> Index(string? search, string? loaiPhieu, DateTime? fromDate, DateTime? toDate, int page = 1)
    {
        // Statistics
        var totalPhieu = await _context.Khos.CountAsync();
        var totalNhap = await _context.Khos.Where(k => k.LoaiPhieu == "Nhap").CountAsync();
        var totalXuat = await _context.Khos.Where(k => k.LoaiPhieu == "Xuat").CountAsync();
        var tongNhap = await _context.Khos.Where(k => k.LoaiPhieu == "Nhap").SumAsync(k => k.ThanhTien ?? 0);
        var tongXuat = await _context.Khos.Where(k => k.LoaiPhieu == "Xuat").SumAsync(k => k.ThanhTien ?? 0);

        ViewBag.TotalPhieu = totalPhieu;
        ViewBag.TotalNhap = totalNhap;
        ViewBag.TotalXuat = totalXuat;
        ViewBag.TongNhap = tongNhap;
        ViewBag.TongXuat = tongXuat;

        // Query
        var query = _context.Khos
            .Include(k => k.MaNhacCuNavigation)
            .Include(k => k.NguoiThucHienNavigation)
            .AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(k => k.MaNhacCuNavigation.TenNhacCu.Contains(search) || k.LyDo.Contains(search));
        }

        if (!string.IsNullOrEmpty(loaiPhieu))
        {
            query = query.Where(k => k.LoaiPhieu == loaiPhieu);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(k => k.NgayTao >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(k => k.NgayTao <= toDate.Value.AddDays(1));
        }

        var pageSize = 20;
        var inventory = await query
            .OrderByDescending(k => k.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling(await query.CountAsync() / (double)pageSize);
        ViewBag.Search = search;
        ViewBag.LoaiPhieu = loaiPhieu;
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

        return View(inventory);
    }

    // GET: /admin/inventory/create (Quick Add - 1 sản phẩm)
    public async Task<IActionResult> Create()
    {
        ViewBag.Products = await _context.NhacCus
            .Where(p => p.TrangThai)
            .OrderBy(p => p.TenNhacCu)
            .ToListAsync();
        return View();
    }

    // POST: /admin/inventory/create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Kho model)
    {
        ModelState.Remove("MaNhacCuNavigation");
        ModelState.Remove("NguoiThucHienNavigation");

        if (!ModelState.IsValid)
        {
            ViewBag.Products = await _context.NhacCus.Where(p => p.TrangThai).OrderBy(p => p.TenNhacCu).ToListAsync();
            return View(model);
        }

        // Get current user ID
        var currentUserEmail = User.FindFirstValue(ClaimTypes.Email);
        var currentUser = await _context.NguoiDungs.FirstOrDefaultAsync(u => u.Email == currentUserEmail);
        if (currentUser == null)
        {
            return Unauthorized();
        }

        // Set values
        model.NguoiThucHien = currentUser.MaNguoiDung;
        model.NgayTao = DateTime.Now;
        model.ThanhTien = (model.DonGia ?? 0) * model.SoLuong;

        // Update stock
        var product = await _context.NhacCus.FindAsync(model.MaNhacCu);
        if (product != null)
        {
            if (model.LoaiPhieu == "Nhap")
            {
                product.SoLuongTon += model.SoLuong;
            }
            else if (model.LoaiPhieu == "Xuat")
            {
                if (product.SoLuongTon < model.SoLuong)
                {
                    ModelState.AddModelError("SoLuong", "Số lượng xuất vượt quá tồn kho!");
                    ViewBag.Products = await _context.NhacCus.Where(p => p.TrangThai).OrderBy(p => p.TenNhacCu).ToListAsync();
                    return View(model);
                }
                product.SoLuongTon -= model.SoLuong;
            }
            _context.Update(product);
        }

        _context.Khos.Add(model);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Tạo phiếu {model.LoaiPhieu.ToLower()} kho thành công!";
        return RedirectToAction(nameof(Index));
    }

    // GET: /admin/inventory/createbatch (Batch - nhiều sản phẩm)
    public async Task<IActionResult> CreateBatch()
    {
        ViewBag.Products = await _context.NhacCus
            .Where(p => p.TrangThai)
            .Select(p => new { p.MaNhacCu, p.TenNhacCu, p.Gia, p.SoLuongTon })
            .OrderBy(p => p.TenNhacCu)
            .ToListAsync();
        return View();
    }

    // POST: /admin/inventory/createbatch
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBatch(string loaiPhieu, string lyDo, string? ghiChu, List<int> productIds, List<int> quantities, List<decimal> prices)
    {
        if (productIds == null || !productIds.Any())
        {
            TempData["ErrorMessage"] = "Vui lòng chọn ít nhất 1 sản phẩm!";
            return RedirectToAction(nameof(CreateBatch));
        }

        var currentUserEmail = User.FindFirstValue(ClaimTypes.Email);
        var currentUser = await _context.NguoiDungs.FirstOrDefaultAsync(u => u.Email == currentUserEmail);
        if (currentUser == null) return Unauthorized();

        // Tạo nhiều phiếu kho
        for (int i = 0; i < productIds.Count; i++)
        {
            var product = await _context.NhacCus.FindAsync(productIds[i]);
            if (product == null) continue;

            var phieu = new Kho
            {
                LoaiPhieu = loaiPhieu,
                MaNhacCu = productIds[i],
                SoLuong = quantities[i],
                DonGia = prices[i],
                ThanhTien = prices[i] * quantities[i],
                NguoiThucHien = currentUser.MaNguoiDung,
                LyDo = lyDo,
                GhiChu = ghiChu,
                NgayTao = DateTime.Now
            };

            // Update stock
            if (loaiPhieu == "Nhap")
            {
                product.SoLuongTon += quantities[i];
            }
            else if (loaiPhieu == "Xuat")
            {
                if (product.SoLuongTon < quantities[i])
                {
                    TempData["ErrorMessage"] = $"Sản phẩm '{product.TenNhacCu}' không đủ tồn kho!";
                    return RedirectToAction(nameof(CreateBatch));
                }
                product.SoLuongTon -= quantities[i];
            }

            _context.Khos.Add(phieu);
            _context.Update(product);
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Tạo {productIds.Count} phiếu {loaiPhieu.ToLower()} kho thành công!";
        return RedirectToAction(nameof(Index));
    }

    // GET: /admin/inventory/edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var phieu = await _context.Khos
            .Include(k => k.MaNhacCuNavigation)
            .FirstOrDefaultAsync(k => k.MaPhieuKho == id);

        if (phieu == null) return NotFound();

        ViewBag.Products = await _context.NhacCus.Where(p => p.TrangThai).OrderBy(p => p.TenNhacCu).ToListAsync();
        return View(phieu);
    }

    // POST: /admin/inventory/edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Kho model)
    {
        if (id != model.MaPhieuKho) return BadRequest();

        var existingPhieu = await _context.Khos.AsNoTracking().FirstOrDefaultAsync(k => k.MaPhieuKho == id);
        if (existingPhieu == null) return NotFound();

        ModelState.Remove("MaNhacCuNavigation");
        ModelState.Remove("NguoiThucHienNavigation");

        if (!ModelState.IsValid)
        {
            ViewBag.Products = await _context.NhacCus.Where(p => p.TrangThai).OrderBy(p => p.TenNhacCu).ToListAsync();
            return View(model);
        }

        // Revert stock cũ
        var product = await _context.NhacCus.FindAsync(existingPhieu.MaNhacCu);
        if (product != null)
        {
            if (existingPhieu.LoaiPhieu == "Nhap")
                product.SoLuongTon -= existingPhieu.SoLuong;
            else
                product.SoLuongTon += existingPhieu.SoLuong;
        }

        // Apply stock mới
        var newProduct = await _context.NhacCus.FindAsync(model.MaNhacCu);
        if (newProduct != null)
        {
            if (model.LoaiPhieu == "Nhap")
                newProduct.SoLuongTon += model.SoLuong;
            else
            {
                if (newProduct.SoLuongTon < model.SoLuong)
                {
                    ModelState.AddModelError("SoLuong", "Số lượng xuất vượt quá tồn kho!");
                    ViewBag.Products = await _context.NhacCus.Where(p => p.TrangThai).OrderBy(p => p.TenNhacCu).ToListAsync();
                    return View(model);
                }
                newProduct.SoLuongTon -= model.SoLuong;
            }
            _context.Update(newProduct);
        }

        model.NgayTao = existingPhieu.NgayTao;
        model.NguoiThucHien = existingPhieu.NguoiThucHien;
        model.ThanhTien = (model.DonGia ?? 0) * model.SoLuong;

        _context.Update(model);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Cập nhật phiếu kho thành công!";
        return RedirectToAction(nameof(Index));
    }

    // GET: /admin/inventory/details/5
    public async Task<IActionResult> Details(int id)
    {
        var phieu = await _context.Khos
            .Include(k => k.MaNhacCuNavigation)
            .Include(k => k.NguoiThucHienNavigation)
            .FirstOrDefaultAsync(k => k.MaPhieuKho == id);

        if (phieu == null) return NotFound();

        return View(phieu);
    }

    // POST: /admin/inventory/delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var phieu = await _context.Khos.FindAsync(id);
        if (phieu == null) return NotFound();

        // Revert stock trước khi xóa
        var product = await _context.NhacCus.FindAsync(phieu.MaNhacCu);
        if (product != null)
        {
            if (phieu.LoaiPhieu == "Nhap")
                product.SoLuongTon -= phieu.SoLuong;
            else
                product.SoLuongTon += phieu.SoLuong;

            _context.Update(product);
        }

        _context.Khos.Remove(phieu);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Đã xóa phiếu kho và revert tồn kho!";
        return RedirectToAction(nameof(Index));
    }

    // API: Get product price for batch form
    [HttpGet]
    public async Task<IActionResult> GetProductPrice(int productId)
    {
        var product = await _context.NhacCus.FindAsync(productId);
        if (product == null)
        {
            return Json(new { success = false });
        }

        return Json(new
        {
            success = true,
            price = product.Gia,
            stock = product.SoLuongTon,
            name = product.TenNhacCu
        });
    }
}
