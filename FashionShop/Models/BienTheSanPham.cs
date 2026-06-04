using System.ComponentModel.DataAnnotations;

namespace FashionShop.Models
{
    public class BienTheSanPham
    {
        public int Id { get; set; }

        public int SanPhamId { get; set; }

        [Required]
        [StringLength(20)]
        public string Size { get; set; } = string.Empty;

        public int SoLuongTon { get; set; }

        // Navigation
        public SanPham? SanPham { get; set; }
    }
}