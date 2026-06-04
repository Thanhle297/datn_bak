using FashionShop.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.MaGiamGia
{
    public class IndexModel : PageModel
    {
        private readonly FashionShopContext _context;

        public IndexModel(FashionShopContext context)
        {
            _context = context;
        }

        public List<Models.MaGiamGia> MaGiamGias { get; set; } = new();

        public async Task OnGetAsync()
        {
            MaGiamGias = await _context.MaGiamGias
                .OrderByDescending(m => m.NgayBatDau)
                .ToListAsync();
        }

        public async Task<IActionResult> OnPostThemAsync(
            string code, string moTa, decimal phanTramGiam,
            decimal donHangToiThieu, int soLuong,
            DateTime ngayBatDau, DateTime ngayKetThuc)
        {
            var maGiamGia = new Models.MaGiamGia
            {
                Code = code.ToUpper(),
                MoTa = moTa,
                PhanTramGiam = phanTramGiam,
                DonHangToiThieu = donHangToiThieu,
                SoLuong = soLuong,
                NgayBatDau = ngayBatDau,
                NgayKetThuc = ngayKetThuc,
                IsActive = true
            };

            _context.MaGiamGias.Add(maGiamGia);
            await _context.SaveChangesAsync();

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostXoaAsync(int id)
        {
            var mg = await _context.MaGiamGias.FindAsync(id);
            if (mg != null)
            {
                _context.MaGiamGias.Remove(mg);
                await _context.SaveChangesAsync();
            }
            return RedirectToPage();
        }
    }
}