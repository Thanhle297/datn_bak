using FashionShop.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.SanPham
{
    public class EditModel : PageModel
    {
        private readonly FashionShopContext _context;
        private readonly IWebHostEnvironment _env;

        public EditModel(FashionShopContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [BindProperty]
        public Models.SanPham SanPham { get; set; } = new();

        [BindProperty]
        public IFormFile? HinhAnhFile { get; set; }

        [BindProperty]
        public List<string> SizeList { get; set; } = new();

        [BindProperty]
        public List<int> SoLuongList { get; set; } = new();

        public List<Models.DanhMuc> DanhMucs { get; set; } = new();
        public List<Models.BienTheSanPham> BienThes { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var sp = await _context.SanPhams
                .Include(s => s.BienThes)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sp == null) return RedirectToPage("Index");

            SanPham = sp;
            BienThes = sp.BienThes.ToList();
            DanhMucs = await _context.DanhMucs.ToListAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id)
        {
            DanhMucs = await _context.DanhMucs.ToListAsync();

            var spDb = await _context.SanPhams
                .Include(s => s.BienThes)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (spDb == null) return RedirectToPage("Index");

            // Cập nhật thông tin sản phẩm
            spDb.TenSanPham = SanPham.TenSanPham;
            spDb.MoTa = SanPham.MoTa;
            spDb.Gia = SanPham.Gia;
            spDb.GiaKhuyenMai = SanPham.GiaKhuyenMai;
            spDb.MauSac = SanPham.MauSac;
            spDb.DanhMucId = SanPham.DanhMucId;
            spDb.GioiTinh = SanPham.GioiTinh;
            spDb.IsActive = SanPham.IsActive;

            // Upload ảnh mới nếu có
            if (HinhAnhFile != null && HinhAnhFile.Length > 0)
            {
                var uploadFolder = Path.Combine(_env.WebRootPath, "images", "products");
                if (!Directory.Exists(uploadFolder))
                    Directory.CreateDirectory(uploadFolder);

                var fileName = Guid.NewGuid() + Path.GetExtension(HinhAnhFile.FileName);
                var filePath = Path.Combine(uploadFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await HinhAnhFile.CopyToAsync(stream);
                }

                spDb.HinhAnh = "/images/products/" + fileName;
            }

            // XÓA hết biến thể cũ
            _context.BienTheSanPhams.RemoveRange(spDb.BienThes);

            // THÊM lại biến thể mới từ form
            int tongSoLuong = 0;
            var sizesText = new List<string>();
            for (int i = 0; i < SizeList.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(SizeList[i]))
                {
                    int sl = i < SoLuongList.Count ? SoLuongList[i] : 0;
                    tongSoLuong += sl;
                    sizesText.Add(SizeList[i].Trim());

                    _context.BienTheSanPhams.Add(new Models.BienTheSanPham
                    {
                        SanPhamId = spDb.Id,
                        Size = SizeList[i].Trim(),
                        SoLuongTon = sl
                    });
                }
            }

            spDb.SoLuongTon = tongSoLuong;
            spDb.Size = string.Join(", ", sizesText);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật sản phẩm thành công!";
            return RedirectToPage("Index");
        }
    }
}