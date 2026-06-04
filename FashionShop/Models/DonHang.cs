using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionShop.Models
{
    public class DonHang
    {
        public int Id { get; set; }

        [Required]
        public string HoTen { get; set; } = string.Empty;

        [Required]
        public string SoDienThoai { get; set; } = string.Empty;

        [Required]
        public string DiaChi { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string? GhiChu { get; set; }

        public DateTime NgayDat { get; set; } = DateTime.Now;

        public string TrangThai { get; set; } = "Chờ xác nhận";

        public string PhuongThucThanhToan { get; set; } = "COD";

        [Column(TypeName = "decimal(18,2)")]
        public decimal TongTien { get; set; }

        public string? UserId { get; set; }

        public ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();
        public bool KhachDaXacNhan { get; set; } = false;

        public DateTime? NgayKhachXacNhan { get; set; }
        public string? TinhThanh { get; set; }      // Tên tỉnh: "Hà Nội"
        public string? TinhThanhCode { get; set; }  // Code: "01"
        public string? QuanHuyen { get; set; }      // Tên quận/huyện: "Hai Bà Trưng"
        public string? QuanHuyenCode { get; set; }  // Code: "008"
        public string? PhuongXa { get; set; }       // Tên xã: "Phường Cảm Hội"
        public string? PhuongXaCode { get; set; }   // Code: "00280"
        public string? DiaChiCuThe { get; set; }    // "Số 51"
    }
}