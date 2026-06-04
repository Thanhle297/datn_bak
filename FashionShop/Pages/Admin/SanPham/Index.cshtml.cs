using FashionShop.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.SanPham
{
    public class IndexModel : PageModel
    {
        private readonly FashionShopContext _context;

        public IndexModel(FashionShopContext context)
        {
            _context = context;
        }

        public List<Models.SanPham> SanPhams { get; set; } = new();
        public List<Models.DanhMuc> DanhMucs { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? DanhMucId { get; set; }

        public async Task OnGetAsync()
        {
            DanhMucs = await _context.DanhMucs.ToListAsync();

            var query = _context.SanPhams.Include(s => s.DanhMuc).AsQueryable();

            if (!string.IsNullOrEmpty(Search))
            {
                query = query.Where(s => s.TenSanPham.Contains(Search));
            }

            if (DanhMucId.HasValue)
            {
                query = query.Where(s => s.DanhMucId == DanhMucId.Value);
            }

            SanPhams = await query.OrderByDescending(s => s.NgayTao).ToListAsync();
        }

        public async Task<IActionResult> OnPostXoaAsync(int id)
        {
            var sp = await _context.SanPhams.FindAsync(id);
            if (sp != null)
            {
                _context.SanPhams.Remove(sp);
                await _context.SaveChangesAsync();
            }
            return RedirectToPage();
        }
    }
}