using FashionShop.Data;
using FashionShop.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin
{
    public class DashboardModel : PageModel
    {
        private readonly FashionShopContext _context;

        public DashboardModel(FashionShopContext context)
        {
            _context = context;
        }

        public decimal TongDoanhThu { get; set; }
        public int TongDonHang { get; set; }
        public int TongSanPham { get; set; }
        public int TongKhachHang { get; set; }
        public List<Models.DonHang> DonHangMoiNhat { get; set; } = new();
        public List<Models.SanPham> SanPhamSapHet { get; set; } = new();
        // ✨ Biểu đồ doanh thu 30 ngày
        public List<DailyRevenue> Last30DaysRevenue { get; set; } = new();

        // ✨ Top sản phẩm bán chạy
        public List<TopProduct> TopProducts { get; set; } = new();

        // ✨ Top khách hàng VIP
        public List<TopCustomer> TopCustomers { get; set; } = new();

        // ✨ Tỷ lệ trạng thái đơn
        public Dictionary<string, int> OrderStatusBreakdown { get; set; } = new();

        // Helper classes
        public class DailyRevenue
        {
            public DateTime Date { get; set; }
            public decimal Revenue { get; set; }
            public int OrderCount { get; set; }
        }

        public class TopProduct
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
            public string? Image { get; set; }
            public int TotalSold { get; set; }
            public decimal TotalRevenue { get; set; }
        }

        public class TopCustomer
        {
            public string Email { get; set; } = "";
            public string Name { get; set; } = "";
            public int OrderCount { get; set; }
            public decimal TotalSpent { get; set; }
        }

        public async Task OnGetAsync()
        {
            // 💰 Doanh thu: chỉ tính đơn đã giao thành công
            TongDoanhThu = await _context.DonHangs
                .Where(d => d.TrangThai == "Đã giao" || d.TrangThai == "Hoàn thành")
                .SumAsync(d => d.TongTien);

            // 📦 Tổng đơn hàng: loại trừ đơn Hủy + Đã hoàn tiền (không phải giao dịch thực)
            TongDonHang = await _context.DonHangs
                .Where(d => d.TrangThai != "Hủy" && d.TrangThai != "Đã hoàn tiền")
                .CountAsync();

            TongSanPham = await _context.SanPhams.CountAsync();

            // 👥 Số khách hàng (đếm theo Email - định danh chính xác nhất)
            TongKhachHang = await _context.DonHangs
                .Where(d => !string.IsNullOrEmpty(d.Email)
                    && d.TrangThai != "Hủy")
                .Select(d => d.Email!.ToLower().Trim())
                .Distinct()
                .CountAsync();
            // ═══════════════════════════════════════════
            // ✨ BIỂU ĐỒ DOANH THU 30 NGÀY GẦN ĐÂY
            // ═══════════════════════════════════════════
            var today = DateTime.Now.Date;
            var thirtyDaysAgo = today.AddDays(-29);

            var revenueByDay = await _context.DonHangs
                .Where(d => d.NgayDat >= thirtyDaysAgo
                    && (d.TrangThai == "Đã giao" || d.TrangThai == "Hoàn thành"))
                .GroupBy(d => d.NgayDat.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    Revenue = g.Sum(d => d.TongTien),
                    Count = g.Count()
                })
                .ToListAsync();

            // Fill đủ 30 ngày (kể cả ngày không có đơn)
            Last30DaysRevenue = Enumerable.Range(0, 30)
                .Select(i => thirtyDaysAgo.AddDays(i))
                .Select(d =>
                {
                    var item = revenueByDay.FirstOrDefault(r => r.Date == d);
                    return new DailyRevenue
                    {
                        Date = d,
                        Revenue = item?.Revenue ?? 0,
                        OrderCount = item?.Count ?? 0
                    };
                })
                .ToList();

            // ═══════════════════════════════════════════
            // ✨ TOP 5 SẢN PHẨM BÁN CHẠY
            // ═══════════════════════════════════════════
            TopProducts = await _context.ChiTietDonHangs
                .Include(c => c.SanPham)
                .Include(c => c.DonHang)
                .Where(c => c.DonHang != null
                    && (c.DonHang.TrangThai == "Đã giao" || c.DonHang.TrangThai == "Hoàn thành"))
                .GroupBy(c => c.SanPhamId)
                .Select(g => new TopProduct
                {
                    Id = g.Key,
                    Name = g.First().SanPham!.TenSanPham,
                    Image = g.First().SanPham!.HinhAnh,
                    TotalSold = g.Sum(c => c.SoLuong),
                    TotalRevenue = g.Sum(c => c.ThanhTien)
                })
                .OrderByDescending(p => p.TotalSold)
                .Take(5)
                .ToListAsync();

            // ═══════════════════════════════════════════
            // ✨ TOP 5 KHÁCH HÀNG VIP
            // ═══════════════════════════════════════════
            TopCustomers = await _context.DonHangs
                .Where(d => !string.IsNullOrEmpty(d.Email)
                    && (d.TrangThai == "Đã giao" || d.TrangThai == "Hoàn thành"))
                .GroupBy(d => d.Email)
                .Select(g => new TopCustomer
                {
                    Email = g.Key!,
                    Name = g.OrderByDescending(d => d.NgayDat).First().HoTen,
                    OrderCount = g.Count(),
                    TotalSpent = g.Sum(d => d.TongTien)
                })
                .OrderByDescending(c => c.TotalSpent)
                .Take(5)
                .ToListAsync();

            // ═══════════════════════════════════════════
            // ✨ TỶ LỆ TRẠNG THÁI ĐƠN
            // ═══════════════════════════════════════════
            var allOrderStatuses = new[] { "Hoàn thành", "Đã giao", "Đang giao", "Hủy", "Đã hoàn tiền", "Khiếu nại" };

            OrderStatusBreakdown = await _context.DonHangs
                .Where(d => allOrderStatuses.Contains(d.TrangThai))
                .GroupBy(d => d.TrangThai)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count);
            // 📋 5 đơn mới nhất
            DonHangMoiNhat = await _context.DonHangs
                .OrderByDescending(d => d.NgayDat)
                .Take(5)
                .ToListAsync();

            // ⚠️ Sản phẩm sắp hết (dưới 10)
            SanPhamSapHet = await _context.SanPhams
                .Where(s => s.SoLuongTon < 10)
                .OrderBy(s => s.SoLuongTon)
                .Take(5)
                .ToListAsync();
        }
    }
}