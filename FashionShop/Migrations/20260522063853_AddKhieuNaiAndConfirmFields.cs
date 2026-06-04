using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FashionShop.Migrations
{
    /// <inheritdoc />
    public partial class AddKhieuNaiAndConfirmFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "KhachDaXacNhan",
                table: "DonHangs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "NgayKhachXacNhan",
                table: "DonHangs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "KhieuNais",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DonHangId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LyDoChinh = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    MoTaChiTiet = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    HinhAnh = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SoDienThoai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PhanHoiAdmin = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayXuLy = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KhieuNais", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KhieuNais_DonHangs_DonHangId",
                        column: x => x.DonHangId,
                        principalTable: "DonHangs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KhieuNais_DonHangId",
                table: "KhieuNais",
                column: "DonHangId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KhieuNais");

            migrationBuilder.DropColumn(
                name: "KhachDaXacNhan",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "NgayKhachXacNhan",
                table: "DonHangs");
        }
    }
}
