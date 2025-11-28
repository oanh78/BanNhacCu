using BanNhacCu.Models;

namespace BanNhacCu.ViewModels
{
    public class HomeViewModel
    {
        // Sản phẩm nổi bật (featured/popular)
        public List<VwNhacCuDayDu> FeaturedProducts { get; set; } = new List<VwNhacCuDayDu>();

        // Sản phẩm mới nhất
        public List<VwNhacCuDayDu> NewArrivals { get; set; } = new List<VwNhacCuDayDu>();

        // Sản phẩm bán chạy (best sellers)
        public List<VwNhacCuDayDu> BestSellers { get; set; } = new List<VwNhacCuDayDu>();

        // Sản phẩm sale/khuyến mãi
        public List<VwNhacCuDayDu> OnSaleProducts { get; set; } = new List<VwNhacCuDayDu>();

        // Danh mục sản phẩm
        public List<DanhMuc> Categories { get; set; } = new List<DanhMuc>();

        // Thống kê
        public int TotalProducts { get; set; }
        public int TotalCategories { get; set; }
        public int TotalCustomers { get; set; }
    }
}
