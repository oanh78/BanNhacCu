using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Models;

[Table("NhacCu")]
[Index("MaDanhMuc", Name = "IX_NhacCu_DanhMuc")]
[Index("TrangThai", Name = "IX_NhacCu_TrangThai")]
public partial class NhacCu
{
    [Key]
    public int MaNhacCu { get; set; }

    [StringLength(200)]
    public string TenNhacCu { get; set; } = null!;

    public int MaDanhMuc { get; set; }

    [StringLength(100)]
    public string? ThuongHieu { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal Gia { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? GiaKhuyenMai { get; set; }

    public string? MoTa { get; set; }

    public string? ThongSoKyThuat { get; set; }

    [StringLength(255)]
    public string? HinhAnhChinh { get; set; }

    public string? HinhAnhPhu { get; set; }

    public int SoLuongTon { get; set; }

    public int LuotXem { get; set; }

    public bool TrangThai { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgayTao { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? NgayCapNhat { get; set; }

    [InverseProperty("MaNhacCuNavigation")]
    public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();

    [InverseProperty("MaNhacCuNavigation")]
    public virtual ICollection<ChiTietGioHang> ChiTietGioHangs { get; set; } = new List<ChiTietGioHang>();

    [InverseProperty("MaNhacCuNavigation")]
    public virtual ICollection<DanhGium> DanhGia { get; set; } = new List<DanhGium>();

    [InverseProperty("MaNhacCuNavigation")]
    public virtual ICollection<Kho> Khos { get; set; } = new List<Kho>();

    [ForeignKey("MaDanhMuc")]
    [InverseProperty("NhacCus")]
    public virtual DanhMuc MaDanhMucNavigation { get; set; } = null!;
}
