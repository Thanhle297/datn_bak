using FashionShop.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.DonHang
{
    [Authorize(Roles = "Admin")]
    public class InHangLoatModel : PageModel
    {
        private readonly FashionShopContext _context;

        public InHangLoatModel(FashionShopContext context)
        {
            _context = context;
        }

        public List<DonHangPrintItem> DonHangList { get; set; } = new();

        public class DonHangPrintItem
        {
            public Models.DonHang DonHang { get; set; } = null!;
            public List<ChiTietInfo> ChiTietList { get; set; } = new();
        }

        public class ChiTietInfo
        {
            public string TenSP { get; set; } = "";
            public int SoLuong { get; set; }
            public decimal DonGia { get; set; }
            public decimal ThanhTien { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(string? ids)
        {
            if (string.IsNullOrWhiteSpace(ids))
            {
                return Page();
            }

            // Parse "1,2,5,8" → [1,2,5,8]
            var idList = ids.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s.Trim(), out var i) ? i : 0)
                .Where(i => i > 0)
                .Distinct()
                .ToList();

            if (!idList.Any()) return Page();

            // Load tất cả đơn được chọn
            var donHangs = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(c => c.SanPham)
                .Where(d => idList.Contains(d.Id))
                .OrderBy(d => d.Id)
                .ToListAsync();

            DonHangList = donHangs.Select(d => new DonHangPrintItem
            {
                DonHang = d,
                ChiTietList = d.ChiTietDonHangs.Select(c => new ChiTietInfo
                {
                    TenSP = c.SanPham?.TenSanPham ?? "Sản phẩm",
                    SoLuong = c.SoLuong,
                    DonGia = c.DonGia,
                    ThanhTien = c.ThanhTien
                }).ToList()
            }).ToList();

            return Page();
        }
    }
}