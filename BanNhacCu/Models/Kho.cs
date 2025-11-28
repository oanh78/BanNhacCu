using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Models;

[Table("Kho")]
public partial class Kho
{
    [Key]
    public int MaPhieuKho { get; set; }

    [StringLength(20)]
    public string LoaiPhieu { get; set; } = null!;

    public int MaNhacCu { get; set; }

    public int SoLuong { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? DonGia { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? ThanhTien { get; set; }

    public int NguoiThucHien { get; set; }

    [StringLength(255)]
    public string? LyDo { get; set; }

    [StringLength(500)]
    public string? GhiChu { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgayTao { get; set; }

    [ForeignKey("MaNhacCu")]
    [InverseProperty("Khos")]
    public virtual NhacCu MaNhacCuNavigation { get; set; } = null!;

    [ForeignKey("NguoiThucHien")]
    [InverseProperty("Khos")]
    public virtual NguoiDung NguoiThucHienNavigation { get; set; } = null!;
}
