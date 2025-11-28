IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(128) NOT NULL,
    [ProviderKey] nvarchar(128) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(128) NOT NULL,
    [Name] nvarchar(128) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
GO

CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
GO

CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
GO

CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
GO

CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
GO

CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
GO

CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'00000000000000_CreateIdentitySchema', N'8.0.19');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

ALTER TABLE [AspNetUsers] ADD [MaNguoiDung] int NULL;
GO

CREATE TABLE [DanhMuc] (
    [MaDanhMuc] int NOT NULL IDENTITY,
    [TenDanhMuc] nvarchar(100) NOT NULL,
    [MoTa] nvarchar(500) NULL,
    [HinhAnh] nvarchar(255) NULL,
    [TrangThai] bit NOT NULL DEFAULT CAST(1 AS bit),
    [NgayTao] datetime NOT NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__DanhMuc__B3750887B641569B] PRIMARY KEY ([MaDanhMuc])
);
GO

CREATE TABLE [NguoiDung] (
    [MaNguoiDung] int NOT NULL IDENTITY,
    [TenDangNhap] nvarchar(50) NOT NULL,
    [MatKhau] nvarchar(255) NOT NULL,
    [HoTen] nvarchar(100) NOT NULL,
    [Email] nvarchar(100) NOT NULL,
    [SoDienThoai] nvarchar(15) NULL,
    [DiaChi] nvarchar(255) NULL,
    [VaiTro] nvarchar(20) NOT NULL DEFAULT N'KhachHang',
    [TrangThai] bit NOT NULL DEFAULT CAST(1 AS bit),
    [NgayTao] datetime NOT NULL DEFAULT ((getdate())),
    [NgayCapNhat] datetime NULL,
    [IdentityUserId] nvarchar(450) NULL,
    CONSTRAINT [PK__NguoiDun__C539D762EFCB5DC2] PRIMARY KEY ([MaNguoiDung]),
    CONSTRAINT [FK_NguoiDung_AspNetUsers_IdentityUserId] FOREIGN KEY ([IdentityUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE SET NULL
);
GO

CREATE TABLE [NhacCu] (
    [MaNhacCu] int NOT NULL IDENTITY,
    [TenNhacCu] nvarchar(200) NOT NULL,
    [MaDanhMuc] int NOT NULL,
    [ThuongHieu] nvarchar(100) NULL,
    [Gia] decimal(18,2) NOT NULL,
    [GiaKhuyenMai] decimal(18,2) NULL,
    [MoTa] nvarchar(max) NULL,
    [ThongSoKyThuat] nvarchar(max) NULL,
    [HinhAnhChinh] nvarchar(255) NULL,
    [HinhAnhPhu] nvarchar(max) NULL,
    [SoLuongTon] int NOT NULL,
    [LuotXem] int NOT NULL,
    [TrangThai] bit NOT NULL DEFAULT CAST(1 AS bit),
    [NgayTao] datetime NOT NULL DEFAULT ((getdate())),
    [NgayCapNhat] datetime NULL,
    CONSTRAINT [PK__NhacCu__E96C4812B3D4267E] PRIMARY KEY ([MaNhacCu]),
    CONSTRAINT [FK__NhacCu__MaDanhMu__45F365D3] FOREIGN KEY ([MaDanhMuc]) REFERENCES [DanhMuc] ([MaDanhMuc])
);
GO

CREATE TABLE [DonHang] (
    [MaDonHang] int NOT NULL IDENTITY,
    [MaNguoiDung] int NOT NULL,
    [MaDonHangCode] nvarchar(20) NOT NULL,
    [TongTien] decimal(18,2) NOT NULL,
    [PhiVanChuyen] decimal(18,2) NOT NULL,
    [TongThanhToan] decimal(18,2) NOT NULL,
    [TenNguoiNhan] nvarchar(100) NOT NULL,
    [SoDienThoaiNhan] nvarchar(15) NOT NULL,
    [DiaChiGiaoHang] nvarchar(255) NOT NULL,
    [PhuongThucThanhToan] nvarchar(50) NOT NULL,
    [TrangThaiThanhToan] nvarchar(50) NOT NULL DEFAULT N'ChuaThanhToan',
    [TrangThaiDonHang] nvarchar(50) NOT NULL DEFAULT N'ChoXacNhan',
    [GhiChu] nvarchar(500) NULL,
    [NgayDat] datetime NOT NULL DEFAULT ((getdate())),
    [NgayCapNhat] datetime NULL,
    CONSTRAINT [PK__DonHang__129584ADD6867E2B] PRIMARY KEY ([MaDonHang]),
    CONSTRAINT [FK__DonHang__MaNguoi__571DF1D5] FOREIGN KEY ([MaNguoiDung]) REFERENCES [NguoiDung] ([MaNguoiDung])
);
GO

CREATE TABLE [GioHang] (
    [MaGioHang] int NOT NULL IDENTITY,
    [MaNguoiDung] int NOT NULL,
    [NgayTao] datetime NOT NULL DEFAULT ((getdate())),
    [NgayCapNhat] datetime NULL,
    CONSTRAINT [PK__GioHang__F5001DA35A36AA75] PRIMARY KEY ([MaGioHang]),
    CONSTRAINT [FK__GioHang__MaNguoi__49C3F6B7] FOREIGN KEY ([MaNguoiDung]) REFERENCES [NguoiDung] ([MaNguoiDung])
);
GO

CREATE TABLE [DanhGia] (
    [MaDanhGia] int NOT NULL IDENTITY,
    [MaNhacCu] int NOT NULL,
    [MaNguoiDung] int NOT NULL,
    [DiemDanhGia] int NOT NULL,
    [NoiDung] nvarchar(1000) NULL,
    [HinhAnh] nvarchar(max) NULL,
    [TrangThai] bit NOT NULL DEFAULT CAST(1 AS bit),
    [NgayTao] datetime NOT NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__DanhGia__AA9515BF32668E36] PRIMARY KEY ([MaDanhGia]),
    CONSTRAINT [FK__DanhGia__MaNguoi__619B8048] FOREIGN KEY ([MaNguoiDung]) REFERENCES [NguoiDung] ([MaNguoiDung]),
    CONSTRAINT [FK__DanhGia__MaNhacC__60A75C0F] FOREIGN KEY ([MaNhacCu]) REFERENCES [NhacCu] ([MaNhacCu])
);
GO

CREATE TABLE [Kho] (
    [MaPhieuKho] int NOT NULL IDENTITY,
    [LoaiPhieu] nvarchar(20) NOT NULL,
    [MaNhacCu] int NOT NULL,
    [SoLuong] int NOT NULL,
    [DonGia] decimal(18,2) NULL,
    [ThanhTien] decimal(18,2) NULL,
    [NguoiThucHien] int NOT NULL,
    [LyDo] nvarchar(255) NULL,
    [GhiChu] nvarchar(500) NULL,
    [NgayTao] datetime NOT NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__Kho__132FE3BAEE286560] PRIMARY KEY ([MaPhieuKho]),
    CONSTRAINT [FK__Kho__MaNhacCu__656C112C] FOREIGN KEY ([MaNhacCu]) REFERENCES [NhacCu] ([MaNhacCu]),
    CONSTRAINT [FK__Kho__NguoiThucHi__66603565] FOREIGN KEY ([NguoiThucHien]) REFERENCES [NguoiDung] ([MaNguoiDung])
);
GO

CREATE TABLE [ChiTietDonHang] (
    [MaChiTietDonHang] int NOT NULL IDENTITY,
    [MaDonHang] int NOT NULL,
    [MaNhacCu] int NOT NULL,
    [TenNhacCu] nvarchar(200) NOT NULL,
    [SoLuong] int NOT NULL,
    [DonGia] decimal(18,2) NOT NULL,
    [ThanhTien] decimal(18,2) NOT NULL,
    CONSTRAINT [PK__ChiTietD__4B0B45DDAF0271EB] PRIMARY KEY ([MaChiTietDonHang]),
    CONSTRAINT [FK__ChiTietDo__MaDon__59FA5E80] FOREIGN KEY ([MaDonHang]) REFERENCES [DonHang] ([MaDonHang]),
    CONSTRAINT [FK__ChiTietDo__MaNha__5AEE82B9] FOREIGN KEY ([MaNhacCu]) REFERENCES [NhacCu] ([MaNhacCu])
);
GO

CREATE TABLE [ChiTietGioHang] (
    [MaChiTietGioHang] int NOT NULL IDENTITY,
    [MaGioHang] int NOT NULL,
    [MaNhacCu] int NOT NULL,
    [SoLuong] int NOT NULL DEFAULT 1,
    [GiaTaiThoiDiem] decimal(18,2) NOT NULL,
    [NgayThem] datetime NOT NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__ChiTietG__BBF47498BC2B043F] PRIMARY KEY ([MaChiTietGioHang]),
    CONSTRAINT [FK__ChiTietGi__MaGio__4E88ABD4] FOREIGN KEY ([MaGioHang]) REFERENCES [GioHang] ([MaGioHang]),
    CONSTRAINT [FK__ChiTietGi__MaNha__4F7CD00D] FOREIGN KEY ([MaNhacCu]) REFERENCES [NhacCu] ([MaNhacCu])
);
GO

CREATE INDEX [IX_ChiTietDonHang_MaDonHang] ON [ChiTietDonHang] ([MaDonHang]);
GO

CREATE INDEX [IX_ChiTietDonHang_MaNhacCu] ON [ChiTietDonHang] ([MaNhacCu]);
GO

CREATE INDEX [IX_ChiTietGioHang_MaGioHang] ON [ChiTietGioHang] ([MaGioHang]);
GO

CREATE INDEX [IX_ChiTietGioHang_MaNhacCu] ON [ChiTietGioHang] ([MaNhacCu]);
GO

CREATE INDEX [IX_DanhGia_MaNguoiDung] ON [DanhGia] ([MaNguoiDung]);
GO

CREATE INDEX [IX_DanhGia_NhacCu] ON [DanhGia] ([MaNhacCu]);
GO

CREATE INDEX [IX_DonHang_NguoiDung] ON [DonHang] ([MaNguoiDung]);
GO

CREATE INDEX [IX_DonHang_TrangThai] ON [DonHang] ([TrangThaiDonHang]);
GO

CREATE UNIQUE INDEX [UQ__DonHang__422988D2D625CDD3] ON [DonHang] ([MaDonHangCode]);
GO

CREATE INDEX [IX_GioHang_MaNguoiDung] ON [GioHang] ([MaNguoiDung]);
GO

CREATE INDEX [IX_Kho_MaNhacCu] ON [Kho] ([MaNhacCu]);
GO

CREATE INDEX [IX_Kho_NguoiThucHien] ON [Kho] ([NguoiThucHien]);
GO

CREATE UNIQUE INDEX [IX_NguoiDung_IdentityUserId] ON [NguoiDung] ([IdentityUserId]) WHERE [IdentityUserId] IS NOT NULL;
GO

CREATE UNIQUE INDEX [UQ__NguoiDun__55F68FC00B908370] ON [NguoiDung] ([TenDangNhap]);
GO

CREATE UNIQUE INDEX [UQ__NguoiDun__A9D1053438B2B62A] ON [NguoiDung] ([Email]);
GO

CREATE INDEX [IX_NhacCu_DanhMuc] ON [NhacCu] ([MaDanhMuc]);
GO

CREATE INDEX [IX_NhacCu_TrangThai] ON [NhacCu] ([TrangThai]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251126034546_InitialCreate', N'8.0.19');
GO

COMMIT;
GO

