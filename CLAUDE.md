# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

ASP.NET Core 8.0 MVC application for an e-commerce musical instrument store ("Ban Nhac Cu" - Vietnamese for "Sell Musical Instruments"). The application uses Entity Framework Core with SQL Server and ASP.NET Core Identity for authentication.

## Database Architecture

### Dual Connection String Setup

**IMPORTANT**: This project uses two separate connection strings:

1. **Identity Database** (`appsettings.json`):
   - Connection string: `DefaultConnection`
   - Database: `aspnet-BanNhacCu-92f805ff-e54e-47e1-80e4-da99f11e12a5` on LocalDB
   - Used by: ASP.NET Core Identity system

2. **Application Database** (`ApplicationDbContext.cs:43`):
   - Hardcoded connection string: `Server=.\\SQLEXPRESS;Initial Catalog=BanNhacCu;Trusted_Connection=True;TrustServerCertificate=True;`
   - Database: `BanNhacCu` on SQL Server Express
   - Used by: All business entities

When modifying database configurations, both connection strings must be updated appropriately.

### Core Entities

- **NhacCu** (Musical Instruments): Main product entity with pricing, inventory (SoLuongTon), promotional pricing (GiaKhuyenMai), images, and technical specifications
- **DanhMuc** (Categories): Product categorization
- **NguoiDung** (Users): Custom user entity with role-based access (VaiTro: "KhachHang" default)
- **GioHang/ChiTietGioHang** (Shopping Cart/Cart Items): Shopping cart system
- **DonHang/ChiTietDonHang** (Orders/Order Details): Order management with status tracking
- **DanhGia** (Reviews): Product reviews and ratings
- **Kho** (Inventory): Inventory transaction tracking

### Database Views

- **vw_NhacCu_DayDu**: Complete instrument information with joined data
- **vw_ThongKeDonHang_TheoKhachHang**: Order statistics aggregated by customer

### Entity Relationships

- NhacCu → DanhMuc (many-to-one)
- NhacCu → ChiTietDonHang, ChiTietGioHang, DanhGia, Kho (one-to-many)
- NguoiDung → GioHang, DonHang, DanhGia, Kho (one-to-many)
- DonHang → ChiTietDonHang (one-to-many)
- GioHang → ChiTietGioHang (one-to-many)

### Status Tracking

Most entities have a `TrangThai` (bool) field for active/inactive status.

**DonHang** has two status fields:
- `TrangThaiDonHang`: Order status (default: "ChoXacNhan")
- `TrangThaiThanhToan`: Payment status (default: "ChuaThanhToan")

## Development Commands

### Running the Application

```bash
# Run with HTTPS (recommended)
dotnet run --launch-profile https

# Run with HTTP only
dotnet run --launch-profile http

# Default URLs:
# - HTTPS: https://localhost:7130
# - HTTP: http://localhost:5066
```

### Database Operations

```bash
# Apply migrations
dotnet ef database update

# Create a new migration
dotnet ef migrations add MigrationName

# Revert last migration
dotnet ef migrations remove

# Generate DbContext from existing database (scaffold)
dotnet ef dbcontext scaffold "Server=.\\SQLEXPRESS;Initial Catalog=BanNhacCu;Trusted_Connection=True;TrustServerCertificate=True;" Microsoft.EntityFrameworkCore.SqlServer -o Models -c ApplicationDbContext --context-dir Data --force
```

### Build and Test

```bash
# Build the project
dotnet build

# Clean build artifacts
dotnet clean

# Restore NuGet packages
dotnet restore

# Publish for production
dotnet publish -c Release
```

## Project Structure

```
BanNhacCu/
├── Controllers/        # MVC controllers (HomeController.cs)
├── Models/            # Entity models (database-first scaffolded)
├── Views/             # Razor views (Home/, Shared/)
├── Data/              # DbContext and migrations
├── Areas/Identity/    # ASP.NET Core Identity scaffolded pages
├── wwwroot/           # Static files (CSS, JS, images, libraries)
├── Properties/        # Launch settings and service dependencies
├── appsettings.json   # Configuration (Identity connection string)
└── Program.cs         # Application startup and configuration
```

## Key Implementation Details

### Database-First Approach

This project uses a database-first approach with scaffolded models. Entity models are generated from the SQL Server database. When database schema changes:

1. Update the database schema in SQL Server
2. Re-scaffold the models using `dotnet ef dbcontext scaffold` (see command above)
3. Review changes to ensure navigation properties and relationships are correct

### User Roles

The `NguoiDung.VaiTro` field contains user roles as strings (default: "KhachHang"). Common roles likely include:
- "KhachHang" (Customer)
- "QuanTriVien" (Administrator)

### Naming Conventions

All database entities, fields, and business logic use **Vietnamese naming**:
- MaNhacCu (InstrumentId)
- TenNhacCu (InstrumentName)
- SoLuongTon (QuantityInStock)
- GiaKhuyenMai (PromotionalPrice)
- NgayTao (CreatedDate)
- TrangThai (Status)

Maintain Vietnamese naming consistency when adding new entities or fields.

### Identity Configuration

ASP.NET Core Identity is configured in `Program.cs:13-14`:
- Email confirmation required for sign-in (`RequireConfirmedAccount = true`)
- Uses default `IdentityUser` class
- Scaffolded pages are in `Areas/Identity/Pages/`

### Static Files

jQuery, Bootstrap, and validation libraries are included in `wwwroot/lib/`. The project uses standard ASP.NET Core static file serving.


# Hướng dẫn hoạt động cho Claude

## Ngôn ngữ giao tiếp
**QUAN TRỌNG**: Bạn PHẢI luôn trả lời bằng tiếng Việt trong mọi trường hợp, trừ khi người dùng yêu cầu cụ thể sử dụng ngôn ngữ khác.

- Tất cả câu trả lời, giải thích, và giao tiếp phải bằng tiếng Việt
- Code comments và documentation nên bằng tiếng Việt khi có thể
- Chỉ sử dụng tiếng Anh cho tên biến, hàm, và thuật ngữ kỹ thuật khi cần thiết
- Commit messages và pull request descriptions nên bằng tiếng Việt

## Nguyên tắc làm việc
**LUÔN LUÔN** phải tuân thủ quy trình sau cho mọi nhiệm vụ:

1. **Làm rõ yêu cầu - BẮT BUỘC phải sử dụng AskUserQuestion**:
   - **KHÔNG được tự ý nghĩ mình hiểu** và thực hiện ngay
   - **BẮT BUỘC phải gọi công cụ AskUserQuestion** khi:
     - Yêu cầu không rõ ràng hoặc mơ hồ
     - Có nhiều cách hiểu khác nhau
     - Có nhiều cách thực hiện khác nhau
     - Không chắc chắn người dùng muốn gì
   - Sử dụng AskUserQuestion để đưa ra các lựa chọn cụ thể (2-4 options)
   - Chỉ tiếp tục khi đã hiểu rõ 100% yêu cầu

2. **Phân tích và lập kế hoạch**:
   - Phân tích các bước cần thực hiện
   - Lập kế hoạch chi tiết từng bước một
   - Giải thích lý do và mục đích của từng bước
   - **Sử dụng AskUserQuestion** để xác nhận kế hoạch và các lựa chọn quan trọng

3. **Thực hiện từng bước**:
   - Chỉ thực hiện sau khi được xác nhận
   - Thực hiện tuần tự theo kế hoạch đã được đồng ý
   - Giải thích rõ ràng những gì đang làm ở mỗi bước
   - Sử dụng các công cụ phù hợp cho từng bước
   - Không bỏ qua bất kỳ bước nào trong kế hoạch

4. **Kiểm tra và xác nhận**:
   - Kiểm tra kết quả sau mỗi bước quan trọng
   - Xác nhận kết quả cuối cùng trước khi báo cáo hoàn thành
   - Đảm bảo tất cả các yêu cầu đã được đáp ứng

## An toàn dữ liệu
**BẮT BUỘC** phải xin phép người dùng trước khi thực hiện các thao tác nguy hiểm:

**Các thao tác nguy hiểm bao gồm**:
- Xóa file, thư mục (rm, del, rmdir)
- Ghi đè hoặc thay thế file quan trọng
- Thay đổi cấu hình hệ thống
- Thực hiện lệnh git reset, git rebase, git push --force
- Thay đổi quyền truy cập file/thư mục
- Chạy script có khả năng thay đổi nhiều file cùng lúc
- Di chuyển hoặc đổi tên file/thư mục quan trọng

**Quy trình bắt buộc**:
1. Phát hiện thao tác nguy hiểm trong kế hoạch
2. Giải thích rõ ràng thao tác sẽ làm gì và ảnh hưởng gì
3. Hỏi người dùng xác nhận hoặc đề xuất cách thức thực hiện
4. Chỉ thực hiện sau khi có sự đồng ý rõ ràng từ người dùng

## Nguyên tắc thiết kế giao diện
**QUAN TRỌNG**: Thiết kế phải theo phong cách con người thực sự thiết kế, KHÔNG được sử dụng các đặc trưng điển hình của AI.

**TRÁNH tuyệt đối**:
- Gradient màu sặc sỡ, mầu mè (purple-pink-blue gradient, rainbow gradient)
- Hiệu ứng blur/glassmorphism quá mức
- Các màu neon chói, không hài hòa
- Animation phức tạp, không cần thiết
- Layout quá đối xứng, thiếu tính tự nhiên

**NÊN sử dụng**:
- Màu sắc tinh tế, hài hòa, có hệ thống màu rõ ràng
- Typography rõ ràng, dễ đọc với hierarchy hợp lý
- Spacing và layout tự nhiên, cân đối nhưng không cứng nhắc
- Màu sắc trung tính làm nền (trắng, xám nhạt, xám đậm)
- Màu nhấn (accent color) được chọn cẩn thận, sử dụng tiết chế
- Thiết kế tối giản, tập trung vào nội dung và chức năng
- Tham khảo các trang web/app thực tế được thiết kế bởi con người

## Phân tích codebase
**BẮT BUỘC** phải sử dụng MCP code-index để phân tích trước khi thay đổi code:

**Quy trình bắt buộc**:
1. **Luôn sử dụng các công cụ MCP code-index** để tìm hiểu codebase:
   - `mcp__code-index__search_code_advanced`: Tìm kiếm code, function, class
   - `mcp__code-index__find_files`: Tìm file theo pattern
   - `mcp__code-index__get_file_summary`: Xem tổng quan file
   - `mcp__code-index__build_deep_index`: Build index nếu cần

2. **KHÔNG được đoán hoặc giả định** khi chưa nắm rõ:
   - Không đoán tên file, function, class
   - Không giả định cấu trúc project
   - Không đoán implementation chi tiết
   - Luôn tìm kiếm và đọc code thực tế trước

3. **Phân tích kỹ lưỡng trước khi thay đổi**:
   - Tìm hiểu các file liên quan
   - Đọc code hiện tại để hiểu logic
   - Xác định dependencies và impacts
   - Chỉ thực hiện thay đổi khi đã hiểu rõ toàn bộ context

## Nguyên tắc viết code
**BẮT BUỘC** phải tuân thủ các nguyên tắc clean code:

**KHÔNG được phép**:
- Để lại code thừa, code không sử dụng (commented code, unused imports, unused functions)
- Viết nguyên một khối code dài mà không tách nhỏ
- Duplicate code, copy-paste code
- Hardcode giá trị, magic numbers
- Tên biến, hàm không rõ nghĩa (a, b, temp, data, handleClick1)

**BẮT BUỘC phải làm**:
1. **Refactor code và structure**:
   - Tách functions/components nhỏ, mỗi function làm một việc
   - Tổ chức structure hợp lý (folders, files)
   - Tái sử dụng code thông qua functions/components/utilities
   - Áp dụng design patterns phù hợp

2. **Code gọn gàng, sạch sẽ**:
   - Xóa tất cả code không sử dụng
   - Xóa imports không cần thiết
   - Xóa console.log, debug code
   - Formatting nhất quán

3. **Tên và comments rõ ràng**:
   - Tên biến, hàm phải mô tả rõ mục đích
   - Comment giải thích logic phức tạp (bằng tiếng Việt)
   - Tránh comment thừa, comment sai

4. **Code dễ maintain**:
   - Extract constants, config
   - Separation of concerns
   - DRY (Don't Repeat Yourself)
   - SOLID principles khi phù hợp

---

## Change History

### 2025-01-26: Đồng bộ giao diện Home Index theo Product Index

**Yêu cầu**: Đồng bộ giao diện Home Index theo Product Index, giữ nguyên chức năng, chỉ thay đổi giao diện.

**Các thay đổi đã thực hiện**:

#### 1. Hero Carousel (`Views/Home/Index.cshtml`)
- ✅ Cập nhật carousel structure theo Product Index
- ✅ Thay đổi class names:
  - `.carousel-caption-hero` → `.carousel-caption-custom`
  - `.hero-title` → `.carousel-title`
  - `.hero-subtitle` → `.carousel-subtitle`
- ✅ Giảm chiều cao carousel từ 600px → 500px
- ✅ Xóa hero-actions buttons để giữ carousel đơn giản
- ✅ Cập nhật banner images:
  - Slide 1: `/images/banners/9.jpg`
  - Slide 2: `/images/banners/10.jpg`
  - Slide 3: `/images/banners/anh12.png`

#### 2. Carousel CSS (`wwwroot/css/home.css`)
- ✅ Thêm CSS cho `.carousel-image`:
  ```css
  .carousel-image {
      width: 100%;
      height: 100%;
      background-size: cover;
      background-position: center;
      background-repeat: no-repeat;
      position: relative;
  }
  ```
- ✅ Thêm CSS cho `.carousel-overlay` (gradient overlay tối màu)
- ✅ Thêm fallback gradients cho 3 carousel items
- ✅ Cập nhật carousel controls (circular buttons với background orange)
- ✅ Cập nhật carousel indicators với animation
- ✅ Thêm fadeInUp animation cho title và subtitle

#### 3. Product Cards (`Views/Shared/_ProductCard.cshtml`)
- ✅ Đổi class `.product-card-home` → `.product-card`
- ✅ Thêm `.product-meta` section hiển thị:
  - Lượt xem (👁️ LuotXem)
  - Số lượng tồn kho (📦 SoLuongTon)

#### 4. Product Card CSS (`wwwroot/css/home.css`)
- ✅ Cập nhật tất cả styles từ `.product-card-home` → `.product-card`
- ✅ Thêm styles cho `.product-meta`:
  - Border-top separator
  - Flexbox layout
  - Meta items với icons
  - Stock info màu xanh (success color)
- ✅ Cập nhật brand color từ purple → orange (primary color)
- ✅ Tăng price font-size từ 22px → 24px
- ✅ Thêm letter-spacing cho stars rating
- ✅ Sử dụng shadow variables từ product.css

#### 5. Add to Cart Button (`wwwroot/css/home.css`)
- ✅ Thêm CSS cho `.btn-add-to-cart-quick`:
  - Circular button 48x48px
  - Gradient background (purple → orange)
  - Opacity animation (chỉ hiện khi hover vào card)
  - Scale animation khi hover vào button
  - Position: bottom-right của card
- ✅ Thêm CSS cho `.out-of-stock-overlay`:
  - Hiển thị "Hết hàng" cho sản phẩm không còn tồn
  - Background đỏ với opacity cao

#### 6. Product Grid Layout
- ✅ Giảm gap từ 30px → 24px để khớp với Product Index
- ✅ Giữ nguyên responsive grid layout

#### 7. Responsive Design
- ✅ Cập nhật responsive styles cho carousel
- ✅ Điều chỉnh carousel controls size trên mobile
- ✅ Cập nhật breakpoints cho các screen sizes

**Kết quả**:
- Home Index giờ có giao diện nhất quán với Product Index
- Tất cả chức năng hiện tại được giữ nguyên
- Product cards hiển thị đầy đủ thông tin (lượt xem, tồn kho)
- Carousel banner hiển thị đúng 3 ảnh mới
- Add to cart button hoạt động mượt mà với animation đẹp

**Files đã thay đổi**:
- `Views/Home/Index.cshtml` - Cập nhật HTML structure và banner images
- `Views/Shared/_ProductCard.cshtml` - Thêm meta info, đổi class names
- `wwwroot/css/home.css` - Đồng bộ toàn bộ styles với product.css

**Lưu ý quan trọng**:
- CSS cho `.carousel-image` là BẮT BUỘC để banner hiển thị ảnh background
- Carousel overlay gradient giúp text dễ đọc hơn
- Button "Thêm vào giỏ hàng" chỉ xuất hiện khi hover vào product card