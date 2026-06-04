using System.ComponentModel.DataAnnotations;

namespace FashionShop.Models
{
    public class Banner
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string TieuDe { get; set; } = string.Empty;

        public string? MoTa { get; set; }

        [Required]
        public string HinhAnh { get; set; } = string.Empty;

        public string? Link { get; set; }

        public int ThuTu { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        public DateTime NgayTao { get; set; } = DateTime.Now;
    }
}