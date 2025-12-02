using System.Globalization;

namespace BanNhacCu.Helpers;

/// <summary>
/// Helper class để translate text trong Admin area
/// </summary>
public static class AdminResources
{
    private static readonly Dictionary<string, Dictionary<string, string>> Translations = new()
    {
        // Tiếng Việt
        ["vi-VN"] = new Dictionary<string, string>
        {
            // Menu Sidebar
            ["Dashboard"] = "Dashboard",
            ["Products"] = "Sản phẩm",
            ["Categories"] = "Danh mục",
            ["Orders"] = "Đơn hàng",
            ["Users"] = "Người dùng",
            ["Inventory"] = "Quản lý kho",
            ["Reviews"] = "Đánh giá",
            ["Reports"] = "Báo cáo",
            ["Settings"] = "Cài đặt",
            ["BackToHome"] = "Về trang chủ",

            // Common Buttons
            ["Add"] = "Thêm",
            ["Edit"] = "Sửa",
            ["Delete"] = "Xóa",
            ["View"] = "Xem",
            ["Save"] = "Lưu",
            ["Cancel"] = "Hủy",
            ["Search"] = "Tìm kiếm",
            ["Filter"] = "Lọc",
            ["Reset"] = "Đặt lại",
            ["Create"] = "Tạo mới",
            ["Update"] = "Cập nhật",
            ["Confirm"] = "Xác nhận",
            ["Back"] = "Quay lại",

            // Statistics
            ["Total"] = "Tổng",
            ["Active"] = "Hoạt động",
            ["Inactive"] = "Không hoạt động",
            ["Pending"] = "Chờ xác nhận",
            ["Completed"] = "Hoàn thành",

            // Status
            ["Status"] = "Trạng thái",
            ["Date"] = "Ngày",
            ["Actions"] = "Thao tác",
            ["Details"] = "Chi tiết",

            // Settings Menu
            ["Language"] = "Ngôn ngữ",
            ["Vietnamese"] = "Tiếng Việt",
            ["English"] = "English",
        },

        // English
        ["en-US"] = new Dictionary<string, string>
        {
            // Menu Sidebar
            ["Dashboard"] = "Dashboard",
            ["Products"] = "Products",
            ["Categories"] = "Categories",
            ["Orders"] = "Orders",
            ["Users"] = "Users",
            ["Inventory"] = "Inventory",
            ["Reviews"] = "Reviews",
            ["Reports"] = "Reports",
            ["Settings"] = "Settings",
            ["BackToHome"] = "Back to Home",

            // Common Buttons
            ["Add"] = "Add",
            ["Edit"] = "Edit",
            ["Delete"] = "Delete",
            ["View"] = "View",
            ["Save"] = "Save",
            ["Cancel"] = "Cancel",
            ["Search"] = "Search",
            ["Filter"] = "Filter",
            ["Reset"] = "Reset",
            ["Create"] = "Create",
            ["Update"] = "Update",
            ["Confirm"] = "Confirm",
            ["Back"] = "Back",

            // Statistics
            ["Total"] = "Total",
            ["Active"] = "Active",
            ["Inactive"] = "Inactive",
            ["Pending"] = "Pending",
            ["Completed"] = "Completed",

            // Status
            ["Status"] = "Status",
            ["Date"] = "Date",
            ["Actions"] = "Actions",
            ["Details"] = "Details",

            // Settings Menu
            ["Language"] = "Language",
            ["Vietnamese"] = "Tiếng Việt",
            ["English"] = "English",
        }
    };

    /// <summary>
    /// Lấy text đã translate theo culture hiện tại
    /// </summary>
    public static string Get(string key, string? culture = null)
    {
        // Nếu không chỉ định culture, lấy từ CultureInfo.CurrentUICulture
        culture ??= CultureInfo.CurrentUICulture.Name;

        // Nếu không tìm thấy culture, dùng tiếng Việt
        if (!Translations.ContainsKey(culture))
        {
            culture = "vi-VN";
        }

        // Lấy translation, nếu không có trả về key
        if (Translations[culture].TryGetValue(key, out var translation))
        {
            return translation;
        }

        return key; // Fallback: trả về key nếu không tìm thấy
    }
}
