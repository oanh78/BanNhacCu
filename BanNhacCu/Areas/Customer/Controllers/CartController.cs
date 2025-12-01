using BanNhacCu.Data;
using BanNhacCu.Models;
using BanNhacCu.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Areas.Customer.Controllers;

[Area("Customer")]
public class CartController : Controller
{
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CartController> _logger;

        public CartController(ApplicationDbContext context, ILogger<CartController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Cart/Index - Hiển thị giỏ hàng
        public async Task<IActionResult> Index()
        {
            var cart = await GetOrCreateCartAsync();
            if (cart == null)
            {
                // User chưa đăng nhập, redirect về login
                TempData["Message"] = "Vui lòng đăng nhập để xem giỏ hàng";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Cart") });
            }

            var viewModel = await BuildCartViewModelAsync(cart.MaGioHang);
            return View(viewModel);
        }

        // POST: Cart/AddToCart - Thêm sản phẩm vào giỏ (AJAX)
        [HttpPost]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest request)
        {
            try
            {
                // Kiểm tra sản phẩm tồn tại
                var product = await _context.NhacCus
                    .FirstOrDefaultAsync(p => p.MaNhacCu == request.MaNhacCu && p.TrangThai);

                if (product == null)
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = "Sản phẩm không tồn tại"
                    });
                }

                // Kiểm tra số lượng tồn kho
                if (product.SoLuongTon < request.SoLuong)
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = $"Chỉ còn {product.SoLuongTon} sản phẩm trong kho"
                    });
                }

                // Lấy hoặc tạo giỏ hàng
                var cart = await GetOrCreateCartAsync();
                if (cart == null)
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = "Vui lòng đăng nhập để thêm vào giỏ hàng"
                    });
                }

                // Kiểm tra sản phẩm đã có trong giỏ chưa
                var existingItem = await _context.ChiTietGioHangs
                    .FirstOrDefaultAsync(c => c.MaGioHang == cart.MaGioHang && c.MaNhacCu == request.MaNhacCu);

                if (existingItem != null)
                {
                    // Cập nhật số lượng
                    existingItem.SoLuong += request.SoLuong;

                    // Kiểm tra lại tổng số lượng
                    if (existingItem.SoLuong > product.SoLuongTon)
                    {
                        return Json(new CartResponse
                        {
                            Success = false,
                            Message = $"Chỉ còn {product.SoLuongTon} sản phẩm trong kho"
                        });
                    }
                }
                else
                {
                    // Thêm mới
                    var cartItem = new ChiTietGioHang
                    {
                        MaGioHang = cart.MaGioHang,
                        MaNhacCu = request.MaNhacCu,
                        SoLuong = request.SoLuong,
                        GiaTaiThoiDiem = product.GiaKhuyenMai ?? product.Gia,
                        NgayThem = DateTime.Now
                    };
                    _context.ChiTietGioHangs.Add(cartItem);
                }

                // Cập nhật giỏ hàng
                cart.NgayCapNhat = DateTime.Now;
                await _context.SaveChangesAsync();

                // Lấy thông tin giỏ hàng mới
                var cartInfo = await GetCartInfoAsync(cart.MaGioHang);

                return Json(new CartResponse
                {
                    Success = true,
                    Message = "Đã thêm vào giỏ hàng",
                    CartItemCount = cartInfo.ItemCount,
                    CartTotal = cartInfo.Total
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding to cart");
                return Json(new CartResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại"
                });
            }
        }

        // POST: Cart/UpdateQuantity - Cập nhật số lượng (AJAX)
        [HttpPost]
        public async Task<IActionResult> UpdateQuantity([FromBody] UpdateCartRequest request)
        {
            try
            {
                var cartItem = await _context.ChiTietGioHangs
                    .Include(c => c.MaNhacCuNavigation)
                    .FirstOrDefaultAsync(c => c.MaChiTietGioHang == request.MaChiTietGioHang);

                if (cartItem == null)
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = "Không tìm thấy sản phẩm trong giỏ hàng"
                    });
                }

                // Kiểm tra số lượng
                if (request.SoLuong <= 0)
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = "Số lượng phải lớn hơn 0"
                    });
                }

                if (request.SoLuong > cartItem.MaNhacCuNavigation.SoLuongTon)
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = $"Chỉ còn {cartItem.MaNhacCuNavigation.SoLuongTon} sản phẩm trong kho"
                    });
                }

                // Cập nhật
                cartItem.SoLuong = request.SoLuong;
                cartItem.MaGioHangNavigation.NgayCapNhat = DateTime.Now;
                await _context.SaveChangesAsync();

                var cartInfo = await GetCartInfoAsync(cartItem.MaGioHang);

                return Json(new CartResponse
                {
                    Success = true,
                    Message = "Đã cập nhật số lượng",
                    CartItemCount = cartInfo.ItemCount,
                    CartTotal = cartInfo.Total,
                    Data = new
                    {
                        itemTotal = cartItem.SoLuong * cartItem.GiaTaiThoiDiem
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating quantity");
                return Json(new CartResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại"
                });
            }
        }

        // POST: Cart/RemoveItem - Xóa sản phẩm khỏi giỏ (AJAX)
        [HttpPost]
        public async Task<IActionResult> RemoveItem(int id)
        {
            try
            {
                var cartItem = await _context.ChiTietGioHangs
                    .Include(c => c.MaGioHangNavigation)
                    .FirstOrDefaultAsync(c => c.MaChiTietGioHang == id);

                if (cartItem == null)
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = "Không tìm thấy sản phẩm trong giỏ hàng"
                    });
                }

                var maGioHang = cartItem.MaGioHang;
                _context.ChiTietGioHangs.Remove(cartItem);

                // Cập nhật giỏ hàng
                var cart = await _context.GioHangs.FindAsync(maGioHang);
                if (cart != null)
                {
                    cart.NgayCapNhat = DateTime.Now;
                }

                await _context.SaveChangesAsync();

                var cartInfo = await GetCartInfoAsync(maGioHang);

                return Json(new CartResponse
                {
                    Success = true,
                    Message = "Đã xóa sản phẩm khỏi giỏ hàng",
                    CartItemCount = cartInfo.ItemCount,
                    CartTotal = cartInfo.Total
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing item");
                return Json(new CartResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại"
                });
            }
        }

        // POST: Cart/Clear - Xóa toàn bộ giỏ hàng
        [HttpPost]
        public async Task<IActionResult> Clear()
        {
            try
            {
                var cart = await GetOrCreateCartAsync();
                if (cart == null)
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = "Không tìm thấy giỏ hàng"
                    });
                }

                // Xóa tất cả items
                var items = await _context.ChiTietGioHangs
                    .Where(c => c.MaGioHang == cart.MaGioHang)
                    .ToListAsync();

                _context.ChiTietGioHangs.RemoveRange(items);
                cart.NgayCapNhat = DateTime.Now;
                await _context.SaveChangesAsync();

                return Json(new CartResponse
                {
                    Success = true,
                    Message = "Đã xóa toàn bộ giỏ hàng",
                    CartItemCount = 0,
                    CartTotal = 0
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing cart");
                return Json(new CartResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra, vui lòng thử lại"
                });
            }
        }

        // API: GET Cart/GetCartCount - Lấy số lượng item trong giỏ (cho header badge)
        [HttpGet]
        public async Task<IActionResult> GetCartCount()
        {
            var cart = await GetOrCreateCartAsync();
            if (cart == null)
            {
                return Json(new { count = 0 });
            }

            var count = await _context.ChiTietGioHangs
                .Where(c => c.MaGioHang == cart.MaGioHang)
                .SumAsync(c => c.SoLuong);

            return Json(new { count });
        }

        #region Helper Methods

        // Lấy hoặc tạo giỏ hàng cho user hiện tại
        private async Task<GioHang?> GetOrCreateCartAsync()
        {
            // Lấy userId từ session hoặc claims
            // Tạm thời dùng session để demo (sau này sẽ dùng Identity)
            var userId = HttpContext.Session.GetInt32("UserId");

            // Nếu chưa có UserId trong session, tạo một demo user (guest)
            if (!userId.HasValue)
            {
                // Kiểm tra xem có user demo trong database chưa
                var demoUser = await _context.NguoiDungs
                    .FirstOrDefaultAsync(u => u.TenDangNhap == "guest");

                if (demoUser == null)
                {
                    // Tạo demo user với đầy đủ thông tin bắt buộc
                    demoUser = new NguoiDung
                    {
                        TenDangNhap = "guest",
                        HoTen = "Khách hàng",
                        Email = "guest@demo.com",
                        SoDienThoai = "0000000000",
                        MatKhau = "guest123", // Password đơn giản cho demo
                        VaiTro = "Customer",
                        TrangThai = true,
                        NgayTao = DateTime.Now
                    };
                    _context.NguoiDungs.Add(demoUser);
                    await _context.SaveChangesAsync();
                }

                // Lưu userId vào session
                HttpContext.Session.SetInt32("UserId", demoUser.MaNguoiDung);
                userId = demoUser.MaNguoiDung;
            }

            // Tìm giỏ hàng của user
            var cart = await _context.GioHangs
                .FirstOrDefaultAsync(g => g.MaNguoiDung == userId.Value);

            // Nếu chưa có, tạo mới
            if (cart == null)
            {
                cart = new GioHang
                {
                    MaNguoiDung = userId.Value,
                    NgayTao = DateTime.Now,
                    NgayCapNhat = DateTime.Now
                };
                _context.GioHangs.Add(cart);
                await _context.SaveChangesAsync();
            }

            return cart;
        }

        // Build CartViewModel từ database
        private async Task<CartViewModel> BuildCartViewModelAsync(int maGioHang)
        {
            var items = await _context.ChiTietGioHangs
                .Where(c => c.MaGioHang == maGioHang)
                .Include(c => c.MaNhacCuNavigation)
                .Select(c => new CartItemViewModel
                {
                    MaChiTietGioHang = c.MaChiTietGioHang,
                    MaNhacCu = c.MaNhacCu,
                    TenNhacCu = c.MaNhacCuNavigation.TenNhacCu,
                    SoLuong = c.SoLuong,
                    GiaTaiThoiDiem = c.GiaTaiThoiDiem,
                    GiaGoc = c.MaNhacCuNavigation.Gia,
                    GiaKhuyenMai = c.MaNhacCuNavigation.GiaKhuyenMai,
                    SoLuongTon = c.MaNhacCuNavigation.SoLuongTon,
                    NgayThem = c.NgayThem
                })
                .ToListAsync();

            // Lấy thông tin bổ sung từ View (có hình ảnh, thương hiệu, danh mục)
            foreach (var item in items)
            {
                var productDetail = await _context.VwNhacCuDayDus
                    .FirstOrDefaultAsync(p => p.MaNhacCu == item.MaNhacCu);

                if (productDetail != null)
                {
                    item.HinhAnhChinh = productDetail.HinhAnhChinh;
                    item.ThuongHieu = productDetail.ThuongHieu;
                    item.TenDanhMuc = productDetail.TenDanhMuc;
                }
            }

            var tongTien = items.Sum(i => i.ThanhTien);
            var phiVanChuyen = tongTien > 0 ? 30000 : 0;

            var cart = await _context.GioHangs.FindAsync(maGioHang);

            return new CartViewModel
            {
                MaGioHang = maGioHang,
                Items = items,
                TongTien = tongTien,
                PhiVanChuyen = phiVanChuyen,
                TongThanhToan = tongTien + phiVanChuyen,
                TongSoLuong = items.Sum(i => i.SoLuong),
                NgayCapNhat = cart?.NgayCapNhat
            };
        }

        // Lấy thông tin tóm tắt giỏ hàng (số lượng và tổng tiền)
        private async Task<(int ItemCount, decimal Total)> GetCartInfoAsync(int maGioHang)
        {
            var items = await _context.ChiTietGioHangs
                .Where(c => c.MaGioHang == maGioHang)
                .ToListAsync();

            var itemCount = items.Sum(i => i.SoLuong);
            var total = items.Sum(i => i.SoLuong * i.GiaTaiThoiDiem);

            return (itemCount, total);
        }

        #endregion
}
