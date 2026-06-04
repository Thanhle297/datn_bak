using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionShop.Models
{
    public class SanPham
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string TenSanPham { get; set; } = string.Empty;

        public string? MoTa { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Gia { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? GiaKhuyenMai { get; set; }

        public int SoLuongTon { get; set; }

        public string? HinhAnh { get; set; }

        public string? Size { get; set; } // S, M, L, XL, XXL

        public string? MauSac { get; set; }
        public string GioiTinh { get; set; } = "Unisex"; // Nam, Nữ, Unisex
        public bool IsActive { get; set; } = true;

        public DateTime NgayTao { get; set; } = DateTime.Now;

        // Foreign key
        public int DanhMucId { get; set; }

        // Navigation property
        public DanhMuc? DanhMuc { get; set; }
        public ICollection<BienTheSanPham> BienThes { get; set; } = new List<BienTheSanPham>();
        public ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();
    }
}