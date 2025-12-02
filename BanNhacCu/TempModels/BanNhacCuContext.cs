using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace BanNhacCu.TempModels;

public partial class BanNhacCuContext : DbContext
{
    public BanNhacCuContext()
    {
    }

    public BanNhacCuContext(DbContextOptions<BanNhacCuContext> options)
        : base(options)
    {
    }

    public virtual DbSet<NguoiDung> NguoiDungs { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Server=.\\SQLEXPRESS;Initial Catalog=BanNhacCu;Trusted_Connection=True;TrustServerCertificate=True;");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NguoiDung>(entity =>
        {
            entity.HasKey(e => e.MaNguoiDung).HasName("PK__NguoiDun__C539D762EFCB5DC2");

            entity.ToTable("NguoiDung");

            entity.HasIndex(e => e.IdentityUserId, "IX_NguoiDung_IdentityUserId")
                .IsUnique()
                .HasFilter("([IdentityUserId] IS NOT NULL)");

            entity.HasIndex(e => e.TenDangNhap, "UQ__NguoiDun__55F68FC00B908370").IsUnique();

            entity.HasIndex(e => e.Email, "UQ__NguoiDun__A9D1053438B2B62A").IsUnique();

            entity.Property(e => e.DiaChi).HasMaxLength(255);
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.HoTen).HasMaxLength(100);
            entity.Property(e => e.MatKhau).HasMaxLength(255);
            entity.Property(e => e.NgayCapNhat).HasColumnType("datetime");
            entity.Property(e => e.NgayTao)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.SoDienThoai).HasMaxLength(15);
            entity.Property(e => e.TenDangNhap).HasMaxLength(50);
            entity.Property(e => e.TrangThai).HasDefaultValue(true);
            entity.Property(e => e.VaiTro)
                .HasMaxLength(20)
                .HasDefaultValue("KhachHang");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
