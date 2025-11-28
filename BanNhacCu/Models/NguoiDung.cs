using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Models;

[Table("NguoiDung")]
[Index("TenDangNhap", Name = "UQ__NguoiDun__55F68FC00B908370", IsUnique = true)]
[Index("Email", Name = "UQ__NguoiDun__A9D1053438B2B62A", IsUnique = true)]
public partial class NguoiDung
{
    [Key]
    public int MaNguoiDung { get; set; }

    [StringLength(50)]
    public string TenDangNhap { get; set; } = null!;

    [StringLength(255)]
    public string MatKhau { get; set; } = null!;

    [StringLength(100)]
    public string HoTen { get; set; } = null!;

    [StringLength(100)]
    public string Email { get; set; } = null!;

    [StringLength(15)]
    public string? SoDienThoai { get; set; }

    [StringLength(255)]
    public string? DiaChi { get; set; }

    [StringLength(20)]
    public string VaiTro { get; set; } = null!;

    public bool TrangThai { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgayTao { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? NgayCapNhat { get; set; }

    /// <summary>
    /// Foreign key tới AspNetUsers (Identity table)
    /// Relationship 1-1 với ApplicationUser
    /// </summary>
    [StringLength(450)]
    public string? IdentityUserId { get; set; }

    /// <summary>
    /// Navigation property tới ApplicationUser (Identity)
    /// </summary>
    [ForeignKey("IdentityUserId")]
    public virtual ApplicationUser? ApplicationUser { get; set; }

    [InverseProperty("MaNguoiDungNavigation")]
    public virtual ICollection<DanhGium> DanhGia { get; set; } = new List<DanhGium>();

    [InverseProperty("MaNguoiDungNavigation")]
    public virtual ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();

    [InverseProperty("MaNguoiDungNavigation")]
    public virtual ICollection<GioHang> GioHangs { get; set; } = new List<GioHang>();

    [InverseProperty("NguoiThucHienNavigation")]
    public virtual ICollection<Kho> Khos { get; set; } = new List<Kho>();
}
