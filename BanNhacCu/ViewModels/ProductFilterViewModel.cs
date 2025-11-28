using BanNhacCu.Models;

namespace BanNhacCu.ViewModels
{
    public class ProductFilterViewModel
    {
        // Dữ liệu sản phẩm
        public List<VwNhacCuDayDu> Products { get; set; } = new List<VwNhacCuDayDu>();

        // Danh sách danh mục để filter
        public List<DanhMuc> Categories { get; set; } = new List<DanhMuc>();

        // Tham số tìm kiếm và lọc
        public string? SearchTerm { get; set; }
        public int? CategoryId { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public string? SortBy { get; set; } // "price-asc", "price-desc", "name", "newest", "popular"

        // Phân trang
        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 12;
        public int TotalItems { get; set; }
        public int TotalPages => (int)Math.Ceiling(TotalItems / (double)PageSize);

        // View mode
        public string ViewMode { get; set; } = "grid"; // "grid" or "list"

        // Thống kê khoảng giá (để hiển thị range slider)
        public decimal PriceRangeMin { get; set; }
        public decimal PriceRangeMax { get; set; }
    }
}
