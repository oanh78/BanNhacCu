using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BanNhacCu.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddIdentityIntegrationColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Thêm column MaNguoiDung vào AspNetUsers (Identity table)
            migrationBuilder.AddColumn<int>(
                name: "MaNguoiDung",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            // Thêm column IdentityUserId vào NguoiDung (Business table - ĐÃ TỒN TẠI)

            migrationBuilder.AddColumn<string>(
                name: "IdentityUserId",
                table: "NguoiDung",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

 
            // Tạo Foreign Key từ AspNetUsers.MaNguoiDung → NguoiDung.MaNguoiDung
 
            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_MaNguoiDung",
                table: "AspNetUsers",
                column: "MaNguoiDung",
                unique: true,
                filter: "[MaNguoiDung] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_NguoiDung_MaNguoiDung",
                table: "AspNetUsers",
                column: "MaNguoiDung",
                principalTable: "NguoiDung",
                principalColumn: "MaNguoiDung",
                onDelete: ReferentialAction.SetNull);

 
            // Tạo Foreign Key từ NguoiDung.IdentityUserId → AspNetUsers.Id
 
            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_IdentityUserId",
                table: "NguoiDung",
                column: "IdentityUserId",
                unique: true,
                filter: "[IdentityUserId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_NguoiDung_AspNetUsers_IdentityUserId",
                table: "NguoiDung",
                column: "IdentityUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop foreign keys
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_NguoiDung_MaNguoiDung",
                table: "AspNetUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_NguoiDung_AspNetUsers_IdentityUserId",
                table: "NguoiDung");

            // Drop indexes
            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_MaNguoiDung",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_NguoiDung_IdentityUserId",
                table: "NguoiDung");

            // Drop columns
            migrationBuilder.DropColumn(
                name: "MaNguoiDung",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "IdentityUserId",
                table: "NguoiDung");
        }
    }
}
