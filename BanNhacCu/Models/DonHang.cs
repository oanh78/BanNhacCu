using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Models;

[Table("DonHang")]
[Index("MaNguoiDung", Name = "IX_DonHang_NguoiDung")]
[Index("TrangThaiDonHang", Name = "IX_DonHang_TrangThai")]
[Index("MaDonHangCode", Name = "UQ__DonHang__422988D2D625CDD3", IsUnique = true)]
public partial class DonHang
{
    [Key]
    public int MaDonHang { get; set; }

    public int MaNguoiDung { get; set; }

    [StringLength(20)]
    public string MaDonHangCode { get; set; } = null!;

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TongTien { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal PhiVanChuyen { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TongThanhToan { get; set; }

    [StringLength(100)]
    public string TenNguoiNhan { get; set; } = null!;

    [StringLength(15)]
    public string SoDienThoaiNhan { get; set; } = null!;

    [StringLength(255)]
    public string DiaChiGiaoHang { get; set; } = null!;

    [StringLength(50)]
    public string PhuongThucThanhToan { get; set; } = null!;

    [StringLength(50)]
    public string TrangThaiThanhToan { get; set; } = null!;

    [StringLength(50)]
    public string TrangThaiDonHang { get; set; } = null!;

    [StringLength(500)]
    public string? GhiChu { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgayDat { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? NgayCapNhat { get; set; }

    [InverseProperty("MaDonHangNavigation")]
    public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();

    [ForeignKey("MaNguoiDung")]
    [InverseProperty("DonHangs")]
    public virtual NguoiDung MaNguoiDungNavigation { get; set; } = null!;
}
