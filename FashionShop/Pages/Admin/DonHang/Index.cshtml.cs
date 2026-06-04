using FashionShop.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.DonHang
{
    public class IndexModel : PageModel
    {
        private readonly FashionShopContext _context;

        public IndexModel(FashionShopContext context)
        {
            _context = context;
        }

        public List<Models.DonHang> DonHangs { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? TrangThai { get; set; }

        public async Task OnGetAsync()
        {
            var query = _context.DonHangs.AsQueryable();

            if (!string.IsNullOrEmpty(Search))
            {
                query = query.Where(d => d.HoTen.Contains(Search) || d.SoDienThoai.Contains(Search));
            }

            if (!string.IsNullOrEmpty(TrangThai))
            {
                query = query.Where(d => d.TrangThai == TrangThai);
            }

            DonHangs = await query.OrderByDescending(d => d.NgayDat).ToListAsync();
        }

        public async Task<IActionResult> OnPostXoaAsync(int id)
        {
            var dh = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (dh != null)
            {
                _context.ChiTietDonHangs.RemoveRange(dh.ChiTietDonHangs);
                _context.DonHangs.Remove(dh);
                await _context.SaveChangesAsync();
            }
            return RedirectToPage();
        }
        // ✨ Xoá hàng loạt nhiều đơn
        public async Task<IActionResult> OnPostXoaHangLoatAsync(string ids)
        {
            if (string.IsNullOrWhiteSpace(ids))
            {
                TempData["Error"] = "Không có đơn hàng nào được chọn";
                return RedirectToPage();
            }

            // Parse "1,2,5,8" → [1,2,5,8]
            var idList = ids.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s.Trim(), out var i) ? i : 0)
                .Where(i => i > 0)
                .Distinct()
                .ToList();

            if (!idList.Any())
            {
                TempData["Error"] = "Danh sách đơn hàng không hợp lệ";
                return RedirectToPage();
            }

            // Load các đơn cần xoá (kèm chi tiết)
            var donHangsToDelete = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                .Where(d => idList.Contains(d.Id))
                .ToListAsync();

            if (!donHangsToDelete.Any())
            {
                TempData["Error"] = "Không tìm thấy đơn hàng nào để xoá";
                return RedirectToPage();
            }

            // Xoá chi tiết trước, sau đó xoá đơn
            foreach (var dh in donHangsToDelete)
            {
                _context.ChiTietDonHangs.RemoveRange(dh.ChiTietDonHangs);
            }
            _context.DonHangs.RemoveRange(donHangsToDelete);

            await _context.SaveChangesAsync();

            TempData["Success"] = $"✓ Đã xoá thành công {donHangsToDelete.Count} đơn hàng";
            return RedirectToPage();
        }
    }
}