using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Models;

[Keyless]
public partial class VwThongKeDonHangTheoKhachHang
{
    public int MaNguoiDung { get; set; }

    [StringLength(100)]
    public string HoTen { get; set; } = null!;

    [StringLength(100)]
    public string Email { get; set; } = null!;

    public int? TongSoDonHang { get; set; }

    [Column(TypeName = "decimal(38, 2)")]
    public decimal? TongGiaTriMuaHang { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? DonHangGanNhat { get; set; }
}
