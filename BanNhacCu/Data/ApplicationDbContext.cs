using System;
using System.Collections.Generic;
using BanNhacCu.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.Data;

/// <summary>
/// ApplicationDbContext - Kết hợp cả Identity và Business entities
/// Kế thừa từ IdentityDbContext để sử dụng ASP.NET Core Identity
/// </summary>
public partial class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext()
    {
    }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<ChiTietDonHang> ChiTietDonHangs { get; set; }

    public virtual DbSet<ChiTietGioHang> ChiTietGioHangs { get; set; }

    public virtual DbSet<DanhGium> DanhGia { get; set; }

    public virtual DbSet<DanhMuc> DanhMucs { get; set; }

    public virtual DbSet<DonHang> DonHangs { get; set; }

    public virtual DbSet<GioHang> GioHangs { get; set; }

    public virtual DbSet<Kho> Khos { get; set; }

    public virtual DbSet<NguoiDung> NguoiDungs { get; set; }

    public virtual DbSet<NhacCu> NhacCus { get; set; }

    public virtual DbSet<VwNhacCuDayDu> VwNhacCuDayDus { get; set; }

    public virtual DbSet<VwThongKeDonHangTheoKhachHang> VwThongKeDonHangTheoKhachHangs { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Connection string được inject từ Program.cs thông qua Dependency Injection
        // Không cần hardcode connection string ở đây nữa
        // Chỉ config khi optionsBuilder chưa được configure (cho trường hợp sử dụng migrations)
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer("Server=.\\SQLEXPRESS;Initial Catalog=BanNhacCu;Trusted_Connection=True;TrustServerCertificate=True;");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // QUAN TRỌNG: Gọi base để config Identity tables (AspNetUsers, AspNetRoles, etc.)
        base.OnModelCreating(modelBuilder);

        // Cấu hình relationship giữa ApplicationUser và NguoiDung (1-1)
        modelBuilder.Entity<ApplicationUser>()
            .HasOne(au => au.NguoiDung)
            .WithOne(nd => nd.ApplicationUser)
            .HasForeignKey<ApplicationUser>(au => au.MaNguoiDung)
            .OnDelete(DeleteBehavior.SetNull); // Khi xóa NguoiDung, set MaNguoiDung = null trong AspNetUsers

        modelBuilder.Entity<NguoiDung>()
            .HasOne(nd => nd.ApplicationUser)
            .WithOne(au => au.NguoiDung)
            .HasForeignKey<NguoiDung>(nd => nd.IdentityUserId)
            .OnDelete(DeleteBehavior.SetNull); // Khi xóa AspNetUsers, set IdentityUserId = null trong NguoiDung

        // Business entities configuration (giữ nguyên code cũ)
        modelBuilder.Entity<ChiTietDonHang>(entity =>
        {
            entity.HasKey(e => e.MaChiTietDonHang).HasName("PK__ChiTietD__4B0B45DDAF0271EB");

            entity.HasOne(d => d.MaDonHangNavigation).WithMany(p => p.ChiTietDonHangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChiTietDo__MaDon__59FA5E80");

            entity.HasOne(d => d.MaNhacCuNavigation).WithMany(p => p.ChiTietDonHangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChiTietDo__MaNha__5AEE82B9");
        });

        modelBuilder.Entity<ChiTietGioHang>(entity =>
        {
            entity.HasKey(e => e.MaChiTietGioHang).HasName("PK__ChiTietG__BBF47498BC2B043F");

            entity.Property(e => e.NgayThem).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.SoLuong).HasDefaultValue(1);

            entity.HasOne(d => d.MaGioHangNavigation).WithMany(p => p.ChiTietGioHangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChiTietGi__MaGio__4E88ABD4");

            entity.HasOne(d => d.MaNhacCuNavigation).WithMany(p => p.ChiTietGioHangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChiTietGi__MaNha__4F7CD00D");
        });

        modelBuilder.Entity<DanhGium>(entity =>
        {
            entity.HasKey(e => e.MaDanhGia).HasName("PK__DanhGia__AA9515BF32668E36");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.TrangThai).HasDefaultValue(true);

            entity.HasOne(d => d.MaNguoiDungNavigation).WithMany(p => p.DanhGia)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DanhGia__MaNguoi__619B8048");

            entity.HasOne(d => d.MaNhacCuNavigation).WithMany(p => p.DanhGia)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DanhGia__MaNhacC__60A75C0F");
        });

        modelBuilder.Entity<DanhMuc>(entity =>
        {
            entity.HasKey(e => e.MaDanhMuc).HasName("PK__DanhMuc__B3750887B641569B");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.TrangThai).HasDefaultValue(true);
        });

        modelBuilder.Entity<DonHang>(entity =>
        {
            entity.HasKey(e => e.MaDonHang).HasName("PK__DonHang__129584ADD6867E2B");

            entity.Property(e => e.NgayDat).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.TrangThaiDonHang).HasDefaultValue("ChoXacNhan");
            entity.Property(e => e.TrangThaiThanhToan).HasDefaultValue("ChuaThanhToan");

            entity.HasOne(d => d.MaNguoiDungNavigation).WithMany(p => p.DonHangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DonHang__MaNguoi__571DF1D5");
        });

        modelBuilder.Entity<GioHang>(entity =>
        {
            entity.HasKey(e => e.MaGioHang).HasName("PK__GioHang__F5001DA35A36AA75");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.MaNguoiDungNavigation).WithMany(p => p.GioHangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__GioHang__MaNguoi__49C3F6B7");
        });

        modelBuilder.Entity<Kho>(entity =>
        {
            entity.HasKey(e => e.MaPhieuKho).HasName("PK__Kho__132FE3BAEE286560");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.MaNhacCuNavigation).WithMany(p => p.Khos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Kho__MaNhacCu__656C112C");

            entity.HasOne(d => d.NguoiThucHienNavigation).WithMany(p => p.Khos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Kho__NguoiThucHi__66603565");
        });

        modelBuilder.Entity<NguoiDung>(entity =>
        {
            entity.HasKey(e => e.MaNguoiDung).HasName("PK__NguoiDun__C539D762EFCB5DC2");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.TrangThai).HasDefaultValue(true);
            entity.Property(e => e.VaiTro).HasDefaultValue("KhachHang");
        });

        modelBuilder.Entity<NhacCu>(entity =>
        {
            entity.HasKey(e => e.MaNhacCu).HasName("PK__NhacCu__E96C4812B3D4267E");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.TrangThai).HasDefaultValue(true);

            entity.HasOne(d => d.MaDanhMucNavigation).WithMany(p => p.NhacCus)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__NhacCu__MaDanhMu__45F365D3");
        });

        modelBuilder.Entity<VwNhacCuDayDu>(entity =>
        {
            entity.ToView("vw_NhacCu_DayDu");
        });

        modelBuilder.Entity<VwThongKeDonHangTheoKhachHang>(entity =>
        {
            entity.ToView("vw_ThongKeDonHang_TheoKhachHang");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
