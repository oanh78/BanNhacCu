using System.Diagnostics;
using BanNhacCu.Data;
using BanNhacCu.Models;
using BanNhacCu.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var viewModel = new HomeViewModel();

            // Lấy sản phẩm nổi bật (lượt xem cao, rating cao)
            viewModel.FeaturedProducts = await _context.VwNhacCuDayDus
                .Where(p => p.TrangThai && p.SoLuongTon > 0)
                .OrderByDescending(p => p.LuotXem)
                .ThenByDescending(p => p.DiemTrungBinh ?? 0)
                .Take(8)
                .ToListAsync();

            // Lấy sản phẩm mới nhất
            viewModel.NewArrivals = await _context.VwNhacCuDayDus
                .Where(p => p.TrangThai && p.SoLuongTon > 0)
                .OrderByDescending(p => p.MaNhacCu)
                .Take(8)
                .ToListAsync();

            // Lấy sản phẩm bán chạy (giả định dựa trên lượt xem)
            viewModel.BestSellers = await _context.VwNhacCuDayDus
                .Where(p => p.TrangThai && p.SoLuongTon > 0)
                .OrderByDescending(p => p.LuotXem)
                .Take(8)
                .ToListAsync();

            // Lấy sản phẩm đang sale (có giá khuyến mãi)
            viewModel.OnSaleProducts = await _context.VwNhacCuDayDus
                .Where(p => p.TrangThai && p.SoLuongTon > 0 && p.GiaKhuyenMai.HasValue && p.GiaKhuyenMai < p.Gia)
                .OrderByDescending(p => (p.Gia - p.GiaKhuyenMai) / p.Gia) // Sắp xếp theo % giảm giá
                .Take(8)
                .ToListAsync();

            // Lấy danh mục
            viewModel.Categories = await _context.DanhMucs
                .Where(d => d.TrangThai)
                .OrderBy(d => d.TenDanhMuc)
                .ToListAsync();

            // Thống kê
            viewModel.TotalProducts = await _context.NhacCus.CountAsync(p => p.TrangThai);
            viewModel.TotalCategories = await _context.DanhMucs.CountAsync(d => d.TrangThai);
            viewModel.TotalCustomers = await _context.NguoiDungs.CountAsync(u => u.TrangThai);

            return View(viewModel);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
