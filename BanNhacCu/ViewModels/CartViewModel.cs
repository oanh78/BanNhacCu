using BanNhacCu.Models;

namespace BanNhacCu.ViewModels
{
    // ViewModel cho giỏ hàng
    public class CartViewModel
    {
        public int MaGioHang { get; set; }
        public List<CartItemViewModel> Items { get; set; } = new List<CartItemViewModel>();
        public decimal TongTien { get; set; }
        public decimal PhiVanChuyen { get; set; } = 30000; // Phí ship cố định 30k
        public decimal TongThanhToan { get; set; }
        public int TongSoLuong { get; set; }
        public DateTime? NgayCapNhat { get; set; }
    }

    // ViewModel cho từng item trong giỏ
    public class CartItemViewModel
    {
        public int MaChiTietGioHang { get; set; }
        public int MaNhacCu { get; set; }
        public string TenNhacCu { get; set; } = string.Empty;
        public string? HinhAnhChinh { get; set; }
        public string? ThuongHieu { get; set; }
        public string TenDanhMuc { get; set; } = string.Empty;
        public int SoLuong { get; set; }
        public decimal GiaTaiThoiDiem { get; set; }
        public decimal GiaGoc { get; set; }
        public decimal? GiaKhuyenMai { get; set; }
        public decimal ThanhTien => SoLuong * GiaTaiThoiDiem;
        public int SoLuongTon { get; set; } // Để check số lượng còn trong kho
        public bool ConHang => SoLuongTon > 0;
        public DateTime NgayThem { get; set; }
    }

    // DTO để thêm sản phẩm vào giỏ
    public class AddToCartRequest
    {
        public int MaNhacCu { get; set; }
        public int SoLuong { get; set; } = 1;
    }

    // DTO để cập nhật số lượng
    public class UpdateCartRequest
    {
        public int MaChiTietGioHang { get; set; }
        public int SoLuong { get; set; }
    }

    // Response cho AJAX requests
    public class CartResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int CartItemCount { get; set; }
        public decimal CartTotal { get; set; }
        public object? Data { get; set; }
    }
}
