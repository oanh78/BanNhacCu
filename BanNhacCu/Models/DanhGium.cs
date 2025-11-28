using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Models;

[Index("MaNhacCu", Name = "IX_DanhGia_NhacCu")]
public partial class DanhGium
{
    [Key]
    public int MaDanhGia { get; set; }

    public int MaNhacCu { get; set; }

    public int MaNguoiDung { get; set; }

    public int DiemDanhGia { get; set; }

    [StringLength(1000)]
    public string? NoiDung { get; set; }

    public string? HinhAnh { get; set; }

    public bool TrangThai { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime NgayTao { get; set; }

    [ForeignKey("MaNguoiDung")]
    [InverseProperty("DanhGia")]
    public virtual NguoiDung MaNguoiDungNavigation { get; set; } = null!;

    [ForeignKey("MaNhacCu")]
    [InverseProperty("DanhGia")]
    public virtual NhacCu MaNhacCuNavigation { get; set; } = null!;
}
