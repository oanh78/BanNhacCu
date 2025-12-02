using BanNhacCu.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace BanNhacCu.Services;

/// <summary>
/// Service để generate PDF hóa đơn bằng QuestPDF
/// </summary>
public class InvoiceService
{
    static InvoiceService()
    {
        // Cấu hình QuestPDF license (Community license - miễn phí)
        // QUAN TRỌNG: Phải set TRƯỚC khi sử dụng bất kỳ API nào của QuestPDF
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public InvoiceService()
    {
    }

    /// <summary>
    /// Generate PDF hóa đơn từ DonHang
    /// </summary>
    public byte[] GenerateInvoicePdf(DonHang order)
    {
        if (order == null)
            throw new ArgumentNullException(nameof(order), "Đơn hàng không được null");

        if (order.ChiTietDonHangs == null || !order.ChiTietDonHangs.Any())
            throw new InvalidOperationException("Đơn hàng không có sản phẩm nào");

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(11));

                page.Header().Element(ComposeHeader);
                page.Content().Element(content => ComposeContent(content, order));
                page.Footer().Element(ComposeFooter);
            });
        });

        return document.GeneratePdf();
    }

    /// <summary>
    /// Header: Logo + Thông tin cửa hàng
    /// </summary>
    private void ComposeHeader(IContainer container)
    {
        container.Column(mainColumn =>
        {
            // Row: Logo + Store Info + Invoice Title
            mainColumn.Item().Row(row =>
            {
                // Logo + Store Info (Left)
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text("Orilune Melody")
                        .FontSize(24)
                        .Bold()
                        .FontColor(Colors.Blue.Darken2);

                    column.Item().PaddingTop(5).Text(text =>
                    {
                        text.Span("📍 Địa chỉ: ").Bold();
                        text.Span("123 Nguyễn Văn Cừ, Q.5, TP.HCM");
                    });

                    column.Item().Text(text =>
                    {
                        text.Span("📞 Điện thoại: ").Bold();
                        text.Span("0123 456 789");
                    });

                    column.Item().Text(text =>
                    {
                        text.Span("✉️ Email: ").Bold();
                        text.Span("contact@orilunemelody.com");
                    });
                });

                // Invoice Title (Right)
                row.RelativeItem().AlignRight().Column(column =>
                {
                    column.Item().AlignRight().Text("HÓA ĐƠN BÁN HÀNG")
                        .FontSize(20)
                        .Bold()
                        .FontColor(Colors.Red.Darken1);

                    column.Item().AlignRight().PaddingTop(5).Text("INVOICE")
                        .FontSize(12)
                        .Italic()
                        .FontColor(Colors.Grey.Darken1);
                });
            });

            // Horizontal line
            mainColumn.Item().PaddingTop(10).PaddingBottom(10).BorderBottom(2).BorderColor(Colors.Blue.Darken2);
        });
    }

    /// <summary>
    /// Content: Thông tin đơn hàng + Khách hàng + Sản phẩm + Tổng tiền
    /// </summary>
    private void ComposeContent(IContainer container, DonHang order)
    {
        container.PaddingVertical(10).Column(column =>
        {
            // Section 1: Thông tin đơn hàng + Khách hàng
            column.Item().Row(row =>
            {
                // Thông tin đơn hàng (Left)
                row.RelativeItem().Column(leftColumn =>
                {
                    leftColumn.Item().Text("THÔNG TIN ĐƠN HÀNG")
                        .FontSize(12)
                        .Bold()
                        .FontColor(Colors.Blue.Darken1);

                    leftColumn.Item().PaddingTop(5).Text(text =>
                    {
                        text.Span("Mã đơn hàng: ").Bold();
                        text.Span($"#{order.MaDonHangCode}");
                    });

                    leftColumn.Item().Text(text =>
                    {
                        text.Span("Ngày đặt: ").Bold();
                        text.Span(order.NgayDat.ToString("dd/MM/yyyy HH:mm"));
                    });

                    leftColumn.Item().Text(text =>
                    {
                        text.Span("Trạng thái: ").Bold();
                        text.Span(GetStatusText(order.TrangThaiDonHang));
                    });

                    leftColumn.Item().Text(text =>
                    {
                        text.Span("Thanh toán: ").Bold();
                        text.Span(order.TrangThaiThanhToan == "DaThanhToan" ? "Đã thanh toán" : "Chưa thanh toán");
                    });
                });

                // Thông tin khách hàng (Right)
                row.RelativeItem().Column(rightColumn =>
                {
                    rightColumn.Item().Text("THÔNG TIN KHÁCH HÀNG")
                        .FontSize(12)
                        .Bold()
                        .FontColor(Colors.Blue.Darken1);

                    rightColumn.Item().PaddingTop(5).Text(text =>
                    {
                        text.Span("Họ tên: ").Bold();
                        text.Span(order.TenNguoiNhan);
                    });

                    if (order.MaNguoiDungNavigation?.Email != null)
                    {
                        rightColumn.Item().Text(text =>
                        {
                            text.Span("Email: ").Bold();
                            text.Span(order.MaNguoiDungNavigation.Email);
                        });
                    }

                    rightColumn.Item().Text(text =>
                    {
                        text.Span("Điện thoại: ").Bold();
                        text.Span(order.SoDienThoaiNhan);
                    });

                    rightColumn.Item().Text(text =>
                    {
                        text.Span("Địa chỉ: ").Bold();
                        text.Span(order.DiaChiGiaoHang);
                    });
                });
            });

            // Section 2: Bảng sản phẩm
            column.Item().PaddingTop(20).Table(table =>
            {
                // Define columns
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(40); // STT
                    columns.RelativeColumn(3);  // Tên sản phẩm
                    columns.RelativeColumn(1);  // Đơn giá
                    columns.RelativeColumn(1);  // Số lượng
                    columns.RelativeColumn(1);  // Thành tiền
                });

                // Header
                table.Header(header =>
                {
                    header.Cell().Element(CellStyle).Background(Colors.Blue.Darken2).Text("STT").FontColor(Colors.White).Bold();
                    header.Cell().Element(CellStyle).Background(Colors.Blue.Darken2).Text("Tên sản phẩm").FontColor(Colors.White).Bold();
                    header.Cell().Element(CellStyle).Background(Colors.Blue.Darken2).Text("Đơn giá").FontColor(Colors.White).Bold();
                    header.Cell().Element(CellStyle).Background(Colors.Blue.Darken2).Text("SL").FontColor(Colors.White).Bold();
                    header.Cell().Element(CellStyle).Background(Colors.Blue.Darken2).Text("Thành tiền").FontColor(Colors.White).Bold();

                    static IContainer CellStyle(IContainer container)
                    {
                        return container.Border(1).BorderColor(Colors.Grey.Lighten1).Padding(5);
                    }
                });

                // Body: Danh sách sản phẩm
                int stt = 1;
                foreach (var item in order.ChiTietDonHangs)
                {
                    var backgroundColor = stt % 2 == 0 ? Colors.Grey.Lighten3 : Colors.White;

                    table.Cell().Element(CellStyle).Background(backgroundColor).Text(stt.ToString()).AlignCenter();
                    table.Cell().Element(CellStyle).Background(backgroundColor).Text(item.TenNhacCu);
                    table.Cell().Element(CellStyle).Background(backgroundColor).Text($"{item.DonGia:N0}₫").AlignRight();
                    table.Cell().Element(CellStyle).Background(backgroundColor).Text($"x{item.SoLuong}").AlignCenter();
                    table.Cell().Element(CellStyle).Background(backgroundColor).Text($"{item.ThanhTien:N0}₫").AlignRight().Bold();

                    static IContainer CellStyle(IContainer container)
                    {
                        return container.Border(1).BorderColor(Colors.Grey.Lighten1).Padding(5);
                    }

                    stt++;
                }
            });

            // Section 3: Tổng tiền
            column.Item().PaddingTop(10).AlignRight().Width(250).Column(summaryColumn =>
            {
                summaryColumn.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten1).PaddingVertical(5).Row(row =>
                {
                    row.RelativeItem().Text("Tạm tính:");
                    row.RelativeItem().AlignRight().Text($"{order.TongTien:N0}₫");
                });

                summaryColumn.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten1).PaddingVertical(5).Row(row =>
                {
                    row.RelativeItem().Text("Phí vận chuyển:");
                    row.RelativeItem().AlignRight().Text($"{order.PhiVanChuyen:N0}₫");
                });

                summaryColumn.Item().Background(Colors.Blue.Lighten4).BorderBottom(2).BorderColor(Colors.Blue.Darken2).PaddingVertical(8).PaddingHorizontal(5).Row(row =>
                {
                    row.RelativeItem().Text("TỔNG THANH TOÁN:").FontSize(13).Bold();
                    row.RelativeItem().AlignRight().Text($"{order.TongThanhToan:N0}₫").FontSize(14).Bold().FontColor(Colors.Red.Darken1);
                });
            });

            // Section 4: Ghi chú (nếu có)
            if (!string.IsNullOrEmpty(order.GhiChu))
            {
                column.Item().PaddingTop(15).Column(noteColumn =>
                {
                    noteColumn.Item().Text("Ghi chú:").Bold().FontSize(11);
                    noteColumn.Item().PaddingTop(3).Background(Colors.Yellow.Lighten3).Border(1).BorderColor(Colors.Yellow.Darken1).Padding(8).Text(order.GhiChu).Italic();
                });
            }

            // Section 5: Phương thức thanh toán
            column.Item().PaddingTop(15).Column(paymentColumn =>
            {
                paymentColumn.Item().Text(text =>
                {
                    text.Span("Phương thức thanh toán: ").Bold();
                    text.Span(order.PhuongThucThanhToan == "COD" ? "💵 Thanh toán khi nhận hàng (COD)" : order.PhuongThucThanhToan);
                });
            });

            // Section 6: Cảm ơn
            column.Item().PaddingTop(20).AlignCenter().Column(thankColumn =>
            {
                thankColumn.Item().Text("Cảm ơn quý khách đã mua hàng!")
                    .FontSize(13)
                    .Bold()
                    .FontColor(Colors.Blue.Darken2);

                thankColumn.Item().PaddingTop(3).Text("Mọi thắc mắc xin vui lòng liên hệ: 0123 456 789")
                    .FontSize(10)
                    .Italic()
                    .FontColor(Colors.Grey.Darken1);
            });
        });
    }

    /// <summary>
    /// Footer: Thông tin bổ sung
    /// </summary>
    private void ComposeFooter(IContainer container)
    {
        container.AlignCenter().Column(column =>
        {
            column.Item().BorderTop(1).BorderColor(Colors.Grey.Lighten1).PaddingTop(10)
                .Text($"Hóa đơn được tạo tự động bởi hệ thống • In ngày: {DateTime.Now:dd/MM/yyyy HH:mm}")
                .FontSize(9)
                .FontColor(Colors.Grey.Darken1);

            column.Item().PaddingTop(3)
                .Text("Website: www.orilunemelody.com | Email: contact@orilunemelody.com")
                .FontSize(9)
                .FontColor(Colors.Grey.Darken1);
        });
    }

    /// <summary>
    /// Helper: Convert status code to readable text
    /// </summary>
    private string GetStatusText(string status)
    {
        return status switch
        {
            "ChoXacNhan" => "⏳ Chờ xác nhận",
            "DaXacNhan" => "✅ Đã xác nhận",
            "DangGiao" => "🚚 Đang giao hàng",
            "DaGiao" => "📦 Đã giao hàng",
            "DaHuy" => "❌ Đã hủy",
            _ => status
        };
    }
}
