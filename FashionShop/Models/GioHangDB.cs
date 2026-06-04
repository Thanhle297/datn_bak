using System.ComponentModel.DataAnnotations;

namespace FashionShop.Models
{
    public class GioHangDB
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public int SanPhamId { get; set; }

        [Required]
        [StringLength(255)]
        public string TenSanPham { get; set; } = string.Empty;

        [StringLength(500)]
        public string? HinhAnh { get; set; }

        [Required]
        [StringLength(50)]
        public string Size { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Schema.Column(TypeName = "decimal(18, 2)")]
        public decimal DonGia { get; set; }

        public int SoLuong { get; set; }

        public DateTime NgayThem { get; set; } = DateTime.Now;

        // Navigation
        public SanPham? SanPham { get; set; }
    }
}