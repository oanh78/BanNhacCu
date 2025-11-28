using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations.Schema;

namespace BanNhacCu.Models;

/// <summary>
/// Custom Identity User - Kế thừa IdentityUser để tích hợp với ASP.NET Core Identity
/// Tạo relationship 1-1 với NguoiDung entity (business data)
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>
    /// Navigation property tới NguoiDung (business entity)
    /// Relationship 1-1: Một AspNetUsers tương ứng với một NguoiDung
    /// </summary>
    [ForeignKey("MaNguoiDung")]
    public virtual NguoiDung? NguoiDung { get; set; }

    /// <summary>
    /// Foreign key tới bảng NguoiDung
    /// Nullable vì khi user mới đăng ký, record NguoiDung có thể được tạo sau
    /// </summary>
    public int? MaNguoiDung { get; set; }
}
