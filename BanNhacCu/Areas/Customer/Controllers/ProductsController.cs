using BanNhacCu.Data;
using BanNhacCu.Models;
using BanNhacCu.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Areas.Customer.Controllers;

[Area("Customer")]
public class ProductsController : Controller
{
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProductsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Product
        public async Task<IActionResult> Index(
            string? searchTerm,
            int? categoryId,
            decimal? minPrice,
            decimal? maxPrice,
            string? sortBy,
            int page = 1,
            string viewMode = "grid")
        {
            var viewModel = new ProductFilterViewModel
            {
                SearchTerm = searchTerm,
                CategoryId = categoryId,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                SortBy = sortBy ?? "newest",
                CurrentPage = page,
                ViewMode = viewMode
            };

            // Lấy danh sách danh mục để hiển thị filter
            viewModel.Categories = await _context.DanhMucs
                .Where(d => d.TrangThai)
                .OrderBy(d => d.TenDanhMuc)
                .ToListAsync();

            // Query sản phẩm từ view
            var query = _context.VwNhacCuDayDus
                .Where(p => p.TrangThai && p.SoLuongTon > 0)
                .AsQueryable();

            // Tìm kiếm theo tên
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(p => p.TenNhacCu.Contains(searchTerm) ||
                                        (p.ThuongHieu != null && p.ThuongHieu.Contains(searchTerm)));
            }

            // Lọc theo danh mục
            if (categoryId.HasValue && categoryId > 0)
            {
                query = query.Where(p => p.MaDanhMuc == categoryId.Value);
            }

            // Lọc theo khoảng giá
            if (minPrice.HasValue)
            {
                query = query.Where(p => (p.GiaKhuyenMai ?? p.Gia) >= minPrice.Value);
            }
            if (maxPrice.HasValue)
            {
                query = query.Where(p => (p.GiaKhuyenMai ?? p.Gia) <= maxPrice.Value);
            }

            // Tổng số sản phẩm (trước khi phân trang)
            viewModel.TotalItems = await query.CountAsync();

            // Sắp xếp
            query = sortBy switch
            {
                "price-asc" => query.OrderBy(p => p.GiaKhuyenMai ?? p.Gia),
                "price-desc" => query.OrderByDescending(p => p.GiaKhuyenMai ?? p.Gia),
                "name" => query.OrderBy(p => p.TenNhacCu),
                "popular" => query.OrderByDescending(p => p.LuotXem),
                "rating" => query.OrderByDescending(p => p.DiemTrungBinh ?? 0),
                _ => query.OrderByDescending(p => p.MaNhacCu) // newest
            };

            // Phân trang
            viewModel.Products = await query
                .Skip((page - 1) * viewModel.PageSize)
                .Take(viewModel.PageSize)
                .ToListAsync();

            // Lấy khoảng giá min-max của toàn bộ sản phẩm (để hiển thị slider)
            var allProducts = await _context.VwNhacCuDayDus
                .Where(p => p.TrangThai && p.SoLuongTon > 0)
                .ToListAsync();

            if (allProducts.Any())
            {
                viewModel.PriceRangeMin = allProducts.Min(p => p.GiaKhuyenMai ?? p.Gia);
                viewModel.PriceRangeMax = allProducts.Max(p => p.GiaKhuyenMai ?? p.Gia);
            }

            return View(viewModel);
        }

        // GET: Product/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.VwNhacCuDayDus
                .FirstOrDefaultAsync(p => p.MaNhacCu == id && p.TrangThai);

            if (product == null)
            {
                return NotFound();
            }

            // Cập nhật lượt xem
            var nhacCu = await _context.NhacCus.FindAsync(id);
            if (nhacCu != null)
            {
                nhacCu.LuotXem++;
                await _context.SaveChangesAsync();
            }

            // Lấy đánh giá của sản phẩm
            var reviews = await _context.DanhGia
                .Where(d => d.MaNhacCu == id && d.TrangThai)
                .Include(d => d.MaNguoiDungNavigation)
                .OrderByDescending(d => d.NgayTao)
                .ToListAsync();

            // Lấy sản phẩm liên quan (cùng danh mục)
            var relatedProducts = await _context.VwNhacCuDayDus
                .Where(p => p.MaDanhMuc == product.MaDanhMuc &&
                           p.MaNhacCu != id &&
                           p.TrangThai &&
                           p.SoLuongTon > 0)
                .OrderByDescending(p => p.LuotXem)
                .Take(4)
                .ToListAsync();

            // Lấy thông tin user hiện tại (nếu đã đăng nhập)
            int? currentUserId = null;
            if (User.Identity?.IsAuthenticated == true)
            {
                var applicationUser = await _userManager.GetUserAsync(User);
                if (applicationUser?.MaNguoiDung.HasValue == true)
                {
                    currentUserId = applicationUser.MaNguoiDung.Value;
                }
            }

            ViewBag.Reviews = reviews;
            ViewBag.RelatedProducts = relatedProducts;
            ViewBag.CurrentUserId = currentUserId;

            return View(product);
        }
}
