using System.ComponentModel.DataAnnotations;

namespace FashionShop.Models
{
    public class DanhGia
    {
        public int Id { get; set; }

        public int SanPhamId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string HoTen { get; set; } = string.Empty;

        [Range(1, 5)]
        public int SoSao { get; set; }

        [StringLength(1000)]
        public string? BinhLuan { get; set; }
        [StringLength(2000)]
        public string? HinhAnh { get; set; }  
        public DateTime NgayTao { get; set; } = DateTime.Now;

        public int? DonHangId { get; set; }  

        // Navigation
        public SanPham? SanPham { get; set; }
        public DonHang? DonHang { get; set; }  
    }
}