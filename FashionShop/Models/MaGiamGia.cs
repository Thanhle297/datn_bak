using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionShop.Models
{
    public class MaGiamGia
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Code { get; set; } = string.Empty;

        public string? MoTa { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal PhanTramGiam { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? SoTienGiamToiDa { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal DonHangToiThieu { get; set; } = 0;

        public int SoLuong { get; set; }

        public int DaSuDung { get; set; } = 0;

        public DateTime NgayBatDau { get; set; } = DateTime.Now;

        public DateTime NgayKetThuc { get; set; } = DateTime.Now.AddMonths(1);

        public bool IsActive { get; set; } = true;
    }
}