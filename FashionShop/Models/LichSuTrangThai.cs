using System.ComponentModel.DataAnnotations;

namespace FashionShop.Models
{
    public class LichSuTrangThai
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string LoaiDoiTuong { get; set; } = string.Empty;  // "DonHang" hoặc "YeuCauHoanDon"

        public int DoiTuongId { get; set; }  // Id của đơn hàng hoặc yêu cầu hoàn đơn

        [StringLength(100)]
        public string? TrangThaiCu { get; set; }

        [Required]
        [StringLength(100)]
        public string TrangThaiMoi { get; set; } = string.Empty;

        [StringLength(500)]
        public string? LyDo { get; set; }

        [StringLength(200)]
        public string? NguoiThucHien { get; set; }  // Email admin hoặc "Hệ thống"

        public DateTime NgayDoi { get; set; } = DateTime.Now;
    }
}