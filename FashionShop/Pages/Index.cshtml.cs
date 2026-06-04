using FashionShop.Data;
using FashionShop.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages
{
    public class IndexModel : PageModel
    {
        private readonly FashionShopContext _context;

        public IndexModel(FashionShopContext context)
        {
            _context = context;
        }

        public List<DanhMuc> DanhMucs { get; set; } = new();
        public List<Models.SanPham> SanPhamNoiBat { get; set; } = new(); public List<Banner> Banners { get; set; } = new();

        public async Task OnGetAsync()
        {
            DanhMucs = await _context.DanhMucs
                .Include(d => d.SanPhams)
                .ToListAsync();

            SanPhamNoiBat = await _context.SanPhams
                .Include(s => s.DanhMuc)
                .Where(s => s.IsActive)
                .OrderByDescending(s => s.NgayTao)
                .Take(8)
                .ToListAsync();

            Banners = await _context.Banners
                .Where(b => b.IsActive)
                .OrderBy(b => b.ThuTu)
                .ToListAsync();
        }
    }
}