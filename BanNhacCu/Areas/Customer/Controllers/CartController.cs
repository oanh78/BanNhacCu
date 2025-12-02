using BanNhacCu.Data;
using BanNhacCu.Models;
using BanNhacCu.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize] // YÊU CẦU ĐĂNG NHẬP CHO TẤT CẢ ACTIONS
public class CartController : Controller
{
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CartController> _logger;
        private readonly UserManager<ApplicationUser> _userManager;

        public CartController(
            ApplicationDbContext context,
            ILogger<CartController> logger,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _logger = logger;
            _userManager = userManager;
        }

        // GET: Cart/Index - Hiển thị giỏ hàng
        public async Task<IActionResult> Index()
        {
            var cart = await GetOrCreateCartAsync();
            if (cart == null)
            {
                // User không có NguoiDung record (edge case)
                TempData["ErrorMessage"] = "Không tìm thấy thông tin người dùng. Vui lòng liên hệ admin.";
                return RedirectToAction("Index", "Home", new { area = "Customer" });
            }

            // AUTO-MIGRATE: Chuyển tất cả items cũ sang cart mới
            await MigrateOldCartItemsAsync(cart);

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
                // Lấy giỏ hàng của user hiện tại
                var currentCart = await GetOrCreateCartAsync();
                if (currentCart == null)
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = "Không tìm thấy giỏ hàng"
                    });
                }

                // Tìm item (không verify ownership để tương thích data cũ)
                var cartItem = await _context.ChiTietGioHangs
                    .Include(c => c.MaNhacCuNavigation)
                    .Include(c => c.MaGioHangNavigation)
                    .FirstOrDefaultAsync(c => c.MaChiTietGioHang == request.MaChiTietGioHang);

                if (cartItem == null)
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = "Không tìm thấy sản phẩm trong giỏ hàng"
                    });
                }

                // Auto-migrate: Nếu item thuộc cart cũ, chuyển sang cart mới
                if (cartItem.MaGioHang != currentCart.MaGioHang)
                {
                    _logger.LogInformation($"🔄 Migrating item {request.MaChiTietGioHang} from cart {cartItem.MaGioHang} to cart {currentCart.MaGioHang}");
                    cartItem.MaGioHang = currentCart.MaGioHang;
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
                // Lấy giỏ hàng của user hiện tại
                var currentCart = await GetOrCreateCartAsync();
                if (currentCart == null)
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = "Không tìm thấy giỏ hàng"
                    });
                }

                // Tìm item (tìm theo ID, không verify ownership để tương thích data cũ)
                var cartItem = await _context.ChiTietGioHangs
                    .Include(c => c.MaGioHangNavigation)
                    .FirstOrDefaultAsync(c => c.MaChiTietGioHang == id);

                if (cartItem == null)
                {
                    _logger.LogWarning($"❌ Item {id} not found");
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = "Không tìm thấy sản phẩm trong giỏ hàng"
                    });
                }

                // Auto-migrate: Nếu item thuộc cart cũ, chuyển sang cart mới
                if (cartItem.MaGioHang != currentCart.MaGioHang)
                {
                    _logger.LogInformation($"🔄 Migrating item {id} from cart {cartItem.MaGioHang} to cart {currentCart.MaGioHang}");
                    cartItem.MaGioHang = currentCart.MaGioHang;
                    await _context.SaveChangesAsync();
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

        // POST: Cart/PlaceOrder - Đặt hàng
        [HttpPost]
        public async Task<IActionResult> PlaceOrder([FromBody] CheckoutRequest request)
        {
            try
            {
                // Lấy giỏ hàng hiện tại
                var cart = await GetOrCreateCartAsync();
                if (cart == null)
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = "Không tìm thấy giỏ hàng"
                    });
                }

                // Validation
                if (request.SelectedItemIds == null || !request.SelectedItemIds.Any())
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = "Vui lòng chọn ít nhất 1 sản phẩm để đặt hàng"
                    });
                }

                // Lấy thông tin user
                var applicationUser = await _userManager.GetUserAsync(User);
                if (applicationUser == null || !applicationUser.MaNguoiDung.HasValue)
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = "Không tìm thấy thông tin người dùng"
                    });
                }

                var maNguoiDung = applicationUser.MaNguoiDung.Value;

                // Lấy các items được chọn
                var selectedItems = await _context.ChiTietGioHangs
                    .Include(c => c.MaNhacCuNavigation)
                    .Where(c => request.SelectedItemIds.Contains(c.MaChiTietGioHang))
                    .ToListAsync();

                if (!selectedItems.Any())
                {
                    return Json(new CartResponse
                    {
                        Success = false,
                        Message = "Không tìm thấy sản phẩm được chọn"
                    });
                }

                // Kiểm tra tồn kho
                foreach (var item in selectedItems)
                {
                    if (item.MaNhacCuNavigation.SoLuongTon < item.SoLuong)
                    {
                        return Json(new CartResponse
                        {
                            Success = false,
                            Message = $"Sản phẩm '{item.MaNhacCuNavigation.TenNhacCu}' chỉ còn {item.MaNhacCuNavigation.SoLuongTon} trong kho"
                        });
                    }
                }

                // Tính tổng tiền
                var tongTien = selectedItems.Sum(i => i.SoLuong * i.GiaTaiThoiDiem);
                var phiVanChuyen = 30000m;
                var tongThanhToan = tongTien + phiVanChuyen;

                // Generate mã đơn hàng unique
                var maDonHangCode = $"DH{DateTime.Now:yyyyMMddHHmmss}";

                // Tạo đơn hàng
                var donHang = new DonHang
                {
                    MaNguoiDung = maNguoiDung,
                    MaDonHangCode = maDonHangCode,
                    TongTien = tongTien,
                    PhiVanChuyen = phiVanChuyen,
                    TongThanhToan = tongThanhToan,
                    TenNguoiNhan = request.TenNguoiNhan,
                    SoDienThoaiNhan = request.SoDienThoaiNhan,
                    DiaChiGiaoHang = request.DiaChiGiaoHang,
                    PhuongThucThanhToan = "Tiền mặt",
                    TrangThaiThanhToan = "ChuaThanhToan",
                    TrangThaiDonHang = "ChoXacNhan",
                    GhiChu = request.GhiChu,
                    NgayDat = DateTime.Now
                };

                _context.DonHangs.Add(donHang);
                await _context.SaveChangesAsync();

                // Tạo chi tiết đơn hàng
                foreach (var item in selectedItems)
                {
                    var chiTiet = new ChiTietDonHang
                    {
                        MaDonHang = donHang.MaDonHang,
                        MaNhacCu = item.MaNhacCu,
                        TenNhacCu = item.MaNhacCuNavigation.TenNhacCu,
                        SoLuong = item.SoLuong,
                        DonGia = item.GiaTaiThoiDiem,
                        ThanhTien = item.SoLuong * item.GiaTaiThoiDiem
                    };
                    _context.ChiTietDonHangs.Add(chiTiet);

                    // Giảm số lượng tồn kho
                    item.MaNhacCuNavigation.SoLuongTon -= item.SoLuong;
                }

                // Xóa items đã đặt khỏi giỏ hàng
                _context.ChiTietGioHangs.RemoveRange(selectedItems);

                // Cập nhật giỏ hàng
                cart.NgayCapNhat = DateTime.Now;

                await _context.SaveChangesAsync();

                _logger.LogInformation($"✅ Đơn hàng {maDonHangCode} đã được tạo thành công cho user {applicationUser.Email}");

                return Json(new CartResponse
                {
                    Success = true,
                    Message = $"Đặt hàng thành công! Mã đơn hàng: {maDonHangCode}"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error placing order");
                return Json(new CartResponse
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi đặt hàng. Vui lòng thử lại."
                });
            }
        }

        #region Helper Methods

        // Migrate items cũ từ guest cart hoặc cart cũ sang cart mới của user
        private async Task MigrateOldCartItemsAsync(GioHang currentCart)
        {
            // Lấy ApplicationUser
            var applicationUser = await _userManager.GetUserAsync(User);
            if (applicationUser == null) return;

            // Tìm NguoiDung
            var nguoiDung = await _context.NguoiDungs
                .FirstOrDefaultAsync(n => n.MaNguoiDung == currentCart.MaNguoiDung);
            if (nguoiDung == null) return;

            // Tìm guest user
            var guestUser = await _context.NguoiDungs
                .FirstOrDefaultAsync(u => u.TenDangNhap == "guest");
            if (guestUser == null) return;

            // Tìm giỏ hàng cũ của guest user
            var oldCarts = await _context.GioHangs
                .Where(g => g.MaNguoiDung == guestUser.MaNguoiDung)
                .ToListAsync();

            foreach (var oldCart in oldCarts)
            {
                // Lấy tất cả items từ cart cũ
                var oldItems = await _context.ChiTietGioHangs
                    .Where(c => c.MaGioHang == oldCart.MaGioHang)
                    .ToListAsync();

                if (oldItems.Any())
                {
                    _logger.LogInformation($"🔄 Migrating {oldItems.Count} items from old cart {oldCart.MaGioHang} to new cart {currentCart.MaGioHang}");

                    // Chuyển tất cả items sang cart mới
                    foreach (var item in oldItems)
                    {
                        item.MaGioHang = currentCart.MaGioHang;
                    }

                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"✅ Migrated {oldItems.Count} items successfully");
                }
            }
        }

        // Lấy hoặc tạo giỏ hàng cho user đã đăng nhập
        private async Task<GioHang?> GetOrCreateCartAsync()
        {
            // Lấy ApplicationUser từ Identity
            var applicationUser = await _userManager.GetUserAsync(User);

            _logger.LogInformation($"🔍 DEBUG GetOrCreateCartAsync - User.Identity.Name: {User.Identity?.Name}");
            _logger.LogInformation($"🔍 DEBUG GetOrCreateCartAsync - User.Identity.IsAuthenticated: {User.Identity?.IsAuthenticated}");

            if (applicationUser == null)
            {
                _logger.LogWarning("❌ User not authenticated - applicationUser is NULL");
                return null;
            }

            _logger.LogInformation($"✅ ApplicationUser found: {applicationUser.Email}, Id: {applicationUser.Id}");

            // Lấy MaNguoiDung từ ApplicationUser
            var maNguoiDung = applicationUser.MaNguoiDung;

            _logger.LogInformation($"🔍 DEBUG MaNguoiDung from ApplicationUser: {maNguoiDung}");

            if (!maNguoiDung.HasValue)
            {
                _logger.LogError($"❌ CRITICAL: User {applicationUser.Email} (Id: {applicationUser.Id}) không có MaNguoiDung!");

                // Thử tìm NguoiDung theo IdentityUserId
                var nguoiDung = await _context.NguoiDungs
                    .FirstOrDefaultAsync(n => n.IdentityUserId == applicationUser.Id);

                if (nguoiDung != null)
                {
                    _logger.LogInformation($"✅ Tìm thấy NguoiDung qua IdentityUserId: {nguoiDung.MaNguoiDung}");
                    maNguoiDung = nguoiDung.MaNguoiDung;

                    // Update ApplicationUser.MaNguoiDung
                    applicationUser.MaNguoiDung = nguoiDung.MaNguoiDung;
                    await _userManager.UpdateAsync(applicationUser);
                    _logger.LogInformation($"✅ Đã update ApplicationUser.MaNguoiDung = {nguoiDung.MaNguoiDung}");
                }
                else
                {
                    _logger.LogError($"❌ CRITICAL: Không tìm thấy NguoiDung cho user {applicationUser.Email}");
                    return null;
                }
            }

            _logger.LogInformation($"🔍 Tìm giỏ hàng cho MaNguoiDung: {maNguoiDung}");

            // Tìm giỏ hàng của user
            var cart = await _context.GioHangs
                .FirstOrDefaultAsync(g => g.MaNguoiDung == maNguoiDung.Value);

            // Nếu chưa có, tạo mới
            if (cart == null)
            {
                _logger.LogInformation($"⚠️ Giỏ hàng chưa tồn tại, đang tạo mới...");

                cart = new GioHang
                {
                    MaNguoiDung = maNguoiDung.Value,
                    NgayTao = DateTime.Now,
                    NgayCapNhat = DateTime.Now
                };
                _context.GioHangs.Add(cart);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"✅ Đã tạo giỏ hàng mới - MaGioHang: {cart.MaGioHang}, MaNguoiDung: {maNguoiDung}");
            }
            else
            {
                _logger.LogInformation($"✅ Giỏ hàng đã tồn tại - MaGioHang: {cart.MaGioHang}");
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
