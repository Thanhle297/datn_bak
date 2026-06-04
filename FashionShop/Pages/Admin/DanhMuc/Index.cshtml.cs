using FashionShop.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.DanhMuc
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

        public List<Models.DanhMuc> DanhMucs { get; set; } = new();

        public async Task OnGetAsync()
        {
            DanhMucs = await _context.DanhMucs
                .Include(d => d.SanPhams)
                .ToListAsync();
        }

        public async Task<IActionResult> OnPostThemAsync(string tenDanhMuc, string moTa, IFormFile? hinhAnhFile)
        {
            var danhMuc = new Models.DanhMuc
            {
                TenDanhMuc = tenDanhMuc,
                MoTa = moTa
            };

            // Upload ảnh nếu có
            if (hinhAnhFile != null && hinhAnhFile.Length > 0)
            {
                danhMuc.HinhAnh = await UploadAnh(hinhAnhFile);
            }

            _context.DanhMucs.Add(danhMuc);
            await _context.SaveChangesAsync();
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostSuaAsync(int id, string tenDanhMuc, string moTa, string? hinhAnhCu, IFormFile? hinhAnhFile)
        {
            var danhMuc = await _context.DanhMucs.FindAsync(id);
            if (danhMuc != null)
            {
                danhMuc.TenDanhMuc = tenDanhMuc;
                danhMuc.MoTa = moTa;

                // Upload ảnh mới nếu có
                if (hinhAnhFile != null && hinhAnhFile.Length > 0)
                {
                    danhMuc.HinhAnh = await UploadAnh(hinhAnhFile);
                }
                else
                {
                    danhMuc.HinhAnh = hinhAnhCu;
                }

                await _context.SaveChangesAsync();
            }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostXoaAsync(int id)
        {
            var danhMuc = await _context.DanhMucs.FindAsync(id);
            if (danhMuc != null)
            {
                _context.DanhMucs.Remove(danhMuc);
                await _context.SaveChangesAsync();
            }
            return RedirectToPage();
        }

        private async Task<string> UploadAnh(IFormFile file)
        {
            var uploadFolder = Path.Combine(_env.WebRootPath, "images", "categories");
            if (!Directory.Exists(uploadFolder))
                Directory.CreateDirectory(uploadFolder);

            var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
            var filePath = Path.Combine(uploadFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return "/images/categories/" + fileName;
        }
    }
}