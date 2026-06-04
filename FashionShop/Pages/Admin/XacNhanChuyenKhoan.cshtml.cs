using FashionShop.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin
{
    public class XacNhanChuyenKhoanModel : PageModel
    {
        private readonly FashionShopContext _context;
        private readonly IConfiguration _config;

        public XacNhanChuyenKhoanModel(FashionShopContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        public List<Models.DonHang> PendingOrders { get; set; } = new();
        public string BankName { get; set; } = "";
        public string AccountNumber { get; set; } = "";
        public string AccountName { get; set; } = "";

        public async Task<IActionResult> OnGetAsync()
        {
            BankName = _config["BankInfo:BankName"] ?? "MB Bank";
            AccountNumber = _config["BankInfo:AccountNumber"] ?? "";
            AccountName = _config["BankInfo:AccountName"] ?? "";

            // Lấy tất cả đơn chuyển khoản đang chờ xác nhận
            PendingOrders = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.SanPham)
                .Where(d => d.PhuongThucThanhToan == "Chuyển khoản"
                    && d.TrangThai == "Chờ xác nhận")
                .OrderByDescending(d => d.NgayDat)
                .ToListAsync();

            return Page();
        }

        public async Task<IActionResult> OnPostConfirmAsync(int id)
        {
            var donHang = await _context.DonHangs.FirstOrDefaultAsync(d => d.Id == id);
            if (donHang != null && donHang.TrangThai == "Chờ xác nhận")
            {
                donHang.TrangThai = "Đã xác nhận";
                await _context.SaveChangesAsync();
                TempData["Message"] = $"✓ Đã xác nhận thanh toán đơn #FS{donHang.Id:D6}";
            }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostRejectAsync(int id)
        {
            var donHang = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (donHang != null && donHang.TrangThai == "Chờ xác nhận")
            {
                donHang.TrangThai = "Hủy";

                // Hoàn lại tồn kho
                foreach (var ct in donHang.ChiTietDonHangs)
                {
                    var sp = await _context.SanPhams.FirstOrDefaultAsync(s => s.Id == ct.SanPhamId);
                    if (sp != null) sp.SoLuongTon += ct.SoLuong;
                }

                await _context.SaveChangesAsync();
                TempData["Message"] = $"✓ Đã hủy đơn #FS{donHang.Id:D6} và hoàn lại tồn kho";
            }
            return RedirectToPage();
        }
    }
}