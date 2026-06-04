using System.ComponentModel.DataAnnotations;

namespace FashionShop.Models
{
    public class YeuCauHoanDon
    {
        public int Id { get; set; }

        public int DonHangId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string LyDoChinh { get; set; } = string.Empty;
        // "Sản phẩm lỗi", "Không vừa size", "Không đúng mô tả", "Đổi ý", "Khác"

        [Required]
        [StringLength(2000)]
        public string MoTaChiTiet { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? HinhAnh { get; set; }  // các URL ngăn bởi ;

        // Thông tin ngân hàng nhận hoàn tiền
        [Required]
        [StringLength(50)]
        public string SoTaiKhoan { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string ChuTaiKhoan { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string NganHang { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string TrangThai { get; set; } = "Chờ xử lý";
        // Chờ xử lý / Đã duyệt / Đã nhận hàng / Đã hoàn tiền / Từ chối

        [StringLength(2000)]
        public string? PhanHoiAdmin { get; set; }  // Lý do từ chối hoặc ghi chú

        [StringLength(2000)]
        public string? HuongDanGuiHang { get; set; }  // Hướng dẫn admin gửi cho khách

        [StringLength(50)]
        public string? MaVanDon { get; set; }  // Khách nhập mã vận đơn khi gửi hàng về

        public DateTime NgayTao { get; set; } = DateTime.Now;

        public DateTime? NgayXuLy { get; set; }

        // Navigation
        public DonHang? DonHang { get; set; }
    }
}