using System.ComponentModel.DataAnnotations;

namespace FashionShop.Models
{
    public class ThongBao
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string TieuDe { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? NoiDung { get; set; }

        [StringLength(500)]
        public string? Link { get; set; }  // URL để click vào (vd: /DatHang/ThanhCong/123)

        [StringLength(50)]
        public string Loai { get; set; } = "order_update";
        // Các loại: order_update, return, promotion, system

        [StringLength(50)]
        public string? Icon { get; set; }  // tên FontAwesome icon (vd: fa-truck-fast)

        [StringLength(20)]
        public string? Color { get; set; }  // mã màu accent (vd: #2e7d32)

        public bool DaDoc { get; set; } = false;

        public int? DonHangId { get; set; }  // optional link đến đơn

        public DateTime NgayTao { get; set; } = DateTime.Now;
    }
}