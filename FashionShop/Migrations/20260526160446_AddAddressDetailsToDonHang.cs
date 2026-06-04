using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FashionShop.Migrations
{
    /// <inheritdoc />
    public partial class AddAddressDetailsToDonHang : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DiaChiCuThe",
                table: "DonHangs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhuongXa",
                table: "DonHangs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhuongXaCode",
                table: "DonHangs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "QuanHuyen",
                table: "DonHangs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "QuanHuyenCode",
                table: "DonHangs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TinhThanh",
                table: "DonHangs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TinhThanhCode",
                table: "DonHangs",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DiaChiCuThe",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "PhuongXa",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "PhuongXaCode",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "QuanHuyen",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "QuanHuyenCode",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "TinhThanh",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "TinhThanhCode",
                table: "DonHangs");
        }
    }
}
