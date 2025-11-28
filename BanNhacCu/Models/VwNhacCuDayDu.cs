using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Models;

[Keyless]
public partial class VwNhacCuDayDu
{
    public int MaNhacCu { get; set; }

    [StringLength(200)]
    public string TenNhacCu { get; set; } = null!;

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

    public int SoLuongTon { get; set; }

    public int LuotXem { get; set; }

    public bool TrangThai { get; set; }

    public int MaDanhMuc { get; set; }

    [StringLength(100)]
    public string TenDanhMuc { get; set; } = null!;

    public double? DiemTrungBinh { get; set; }

    public int? SoLuongDanhGia { get; set; }
}
