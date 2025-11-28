using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Models;

[Table("ChiTietGioHang")]
public partial class ChiTietGioHang
{
    [Key]
    public int MaChiTietGioHang { get; set; }

    public int MaGioHang { get; set; }

    public int MaNhacCu { get; set; }

    public int SoLuong { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal GiaTaiThoiDiem { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgayThem { get; set; }

    [ForeignKey("MaGioHang")]
    [InverseProperty("ChiTietGioHangs")]
    public virtual GioHang MaGioHangNavigation { get; set; } = null!;

    [ForeignKey("MaNhacCu")]
    [InverseProperty("ChiTietGioHangs")]
    public virtual NhacCu MaNhacCuNavigation { get; set; } = null!;
}
