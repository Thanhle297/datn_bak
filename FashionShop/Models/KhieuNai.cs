using System.ComponentModel.DataAnnotations;

namespace FashionShop.Models
{
    public class KhieuNai
    {
        public int Id { get; set; }

        public int DonHangId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string LyDoChinh { get; set; } = string.Empty;
        // Vd: "Chưa thấy hàng giao đến", "Shipper không liên hệ"...

        [Required]
        [StringLength(2000)]
        public string MoTaChiTiet { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? HinhAnh { get; set; }  // các URL ảnh, ngăn bởi ;

        [StringLength(20)]
        public string? SoDienThoai { get; set; }

        [Required]
        [StringLength(50)]
        public string TrangThai { get; set; } = "Chờ xử lý";
        // Chờ xử lý / Đã giải quyết / Đã hoàn tiền

        [StringLength(2000)]
        public string? PhanHoiAdmin { get; set; }

        public DateTime NgayTao { get; set; } = DateTime.Now;

        public DateTime? NgayXuLy { get; set; }

        // Navigation
        public DonHang? DonHang { get; set; }
    }
}