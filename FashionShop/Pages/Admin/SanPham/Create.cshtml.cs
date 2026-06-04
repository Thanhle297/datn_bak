using FashionShop.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.SanPham
{
    public class CreateModel : PageModel
    {
        private readonly FashionShopContext _context;
        private readonly IWebHostEnvironment _env;

        public CreateModel(FashionShopContext context, IWebHostEnvironment env)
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

        public async Task OnGetAsync()
        {
            DanhMucs = await _context.DanhMucs.ToListAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            DanhMucs = await _context.DanhMucs.ToListAsync();

            // Upload ảnh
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

                SanPham.HinhAnh = "/images/products/" + fileName;
            }

            // Tính tổng số lượng từ các biến thể
            int tongSoLuong = 0;
            var sizesText = new List<string>();
            for (int i = 0; i < SizeList.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(SizeList[i]))
                {
                    int sl = i < SoLuongList.Count ? SoLuongList[i] : 0;
                    tongSoLuong += sl;
                    sizesText.Add(SizeList[i].Trim());
                }
            }

            SanPham.SoLuongTon = tongSoLuong;
            SanPham.Size = string.Join(", ", sizesText); // Lưu chuỗi size để hiển thị nhanh
            SanPham.NgayTao = DateTime.Now;

            _context.SanPhams.Add(SanPham);
            await _context.SaveChangesAsync();

            // Lưu các biến thể
            for (int i = 0; i < SizeList.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(SizeList[i]))
                {
                    _context.BienTheSanPhams.Add(new Models.BienTheSanPham
                    {
                        SanPhamId = SanPham.Id,
                        Size = SizeList[i].Trim(),
                        SoLuongTon = i < SoLuongList.Count ? SoLuongList[i] : 0
                    });
                }
            }
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thêm sản phẩm thành công!";
            return RedirectToPage("Index");
        }
    }
}