using FashionShop.Data;
using FashionShop.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.DonHang
{
    [Authorize(Roles = "Admin")]
    public class InVanDonModel : PageModel
    {
        private readonly FashionShopContext _context;

        public InVanDonModel(FashionShopContext context)
        {
            _context = context;
        }

        public Models.DonHang? DonHang { get; set; }
        public List<ChiTietInfo> ChiTietList { get; set; } = new();

        public class ChiTietInfo
        {
            public string TenSP { get; set; } = "";
            public int SoLuong { get; set; }
            public decimal DonGia { get; set; }
            public decimal ThanhTien { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            DonHang = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(c => c.SanPham)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (DonHang == null)
            {
                return NotFound();
            }

            ChiTietList = DonHang.ChiTietDonHangs.Select(c => new ChiTietInfo
            {
                TenSP = c.SanPham?.TenSanPham ?? "Sản phẩm",
                SoLuong = c.SoLuong,
                DonGia = c.DonGia,
                ThanhTien = c.ThanhTien
            }).ToList();

            return Page();
        }
    }
}