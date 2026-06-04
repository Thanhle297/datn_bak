using System.ComponentModel.DataAnnotations;

namespace FashionShop.Models
{
    public class DanhMuc
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string TenDanhMuc { get; set; } = string.Empty;

        public string? MoTa { get; set; }

        public string? HinhAnh { get; set; }

        public ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
    }
}