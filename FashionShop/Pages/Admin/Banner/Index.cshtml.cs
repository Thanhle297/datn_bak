using FashionShop.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.Banner
{
    public class IndexModel : PageModel
    {
        private readonly FashionShopContext _context;
        private readonly IWebHostEnvironment _env;

        public IndexModel(FashionShopContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public List<Models.Banner> Banners { get; set; } = new();

        public async Task OnGetAsync()
        {
            Banners = await _context.Banners
                .OrderBy(b => b.ThuTu)
                .ToListAsync();
        }

        public async Task<IActionResult> OnPostThemAsync(
            string tieuDe, string moTa, IFormFile hinhAnhFile,
            string? link, int thuTu)
        {
            if (hinhAnhFile == null || hinhAnhFile.Length == 0)
            {
                return RedirectToPage();
            }

            var uploadFolder = Path.Combine(_env.WebRootPath, "images", "banners");
            if (!Directory.Exists(uploadFolder))
                Directory.CreateDirectory(uploadFolder);

            var fileName = Guid.NewGuid() + Path.GetExtension(hinhAnhFile.FileName);
            var filePath = Path.Combine(uploadFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await hinhAnhFile.CopyToAsync(stream);
            }

            var banner = new Models.Banner
            {
                TieuDe = tieuDe,
                MoTa = moTa,
                HinhAnh = "/images/banners/" + fileName,
                Link = link,
                ThuTu = thuTu,
                IsActive = true,
                NgayTao = DateTime.Now
            };

            _context.Banners.Add(banner);
            await _context.SaveChangesAsync();

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostDoiTrangThaiAsync(int id)
        {
            var banner = await _context.Banners.FindAsync(id);
            if (banner != null)
            {
                banner.IsActive = !banner.IsActive;
                await _context.SaveChangesAsync();
            }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostXoaAsync(int id)
        {
            var banner = await _context.Banners.FindAsync(id);
            if (banner != null)
            {
                _context.Banners.Remove(banner);
                await _context.SaveChangesAsync();
            }
            return RedirectToPage();
        }
    }
}
