namespace FashionShop.Models
{
    public class GioHangItem
    {
        public int SanPhamId { get; set; }
        public string TenSanPham { get; set; } = string.Empty;
        public string? HinhAnh { get; set; }
        public string Size { get; set; } = string.Empty;
        public decimal DonGia { get; set; }
        public int SoLuong { get; set; }

        // Tính tổng tiền của item
        public decimal ThanhTien => DonGia * SoLuong;
    }
}