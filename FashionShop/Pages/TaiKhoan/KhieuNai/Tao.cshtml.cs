using FashionShop.Data;
using FashionShop.Models;
using FashionShop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace FashionShop.Pages.TaiKhoan.KhieuNai
{
    [Authorize]
    public class TaoModel : PageModel
    {
        private readonly FashionShopContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ThongBaoService _thongBaoService;

        public TaoModel(
            FashionShopContext context,
            UserManager<IdentityUser> userManager,
            ThongBaoService thongBaoService)
        {
            _context = context;
            _userManager = userManager;
            _thongBaoService = thongBaoService;
        }

        public DonHang? DonHang { get; set; }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required(ErrorMessage = "Vui lòng chọn vấn đề")]
            public string LyDoChinh { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng mô tả chi tiết")]
            [StringLength(2000, MinimumLength = 10, ErrorMessage = "Mô tả tối thiểu 10 ký tự")]
            public string MoTaChiTiet { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
            [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
            public string SoDienThoai { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            DonHang = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(c => c.SanPham)
                .FirstOrDefaultAsync(d => d.Id == id && d.UserId == user.Id);

            if (DonHang == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng";
                return RedirectToPage("/TaiKhoan/DonHang");
            }

            // Chỉ cho khiếu nại đơn "Đã giao"
            if (DonHang.TrangThai != TrangThaiService.TrangThaiDonHang.DaGiao)
            {
                TempData["Error"] = "Chỉ có thể khiếu nại đơn ở trạng thái 'Đã giao'";
                return RedirectToPage("/TaiKhoan/DonHang");
            }

            // Check đã khiếu nại chưa
            var existed = await _context.KhieuNais.AnyAsync(k => k.DonHangId == id);
            if (existed)
            {
                TempData["Error"] = "Đơn này đã có khiếu nại đang xử lý";
                return RedirectToPage("/TaiKhoan/KhieuNai/Index");
            }

            // Pre-fill SĐT từ profile
            Input.SoDienThoai = user.PhoneNumber ?? DonHang.SoDienThoai;

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id, List<IFormFile>? hinhAnh)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            DonHang = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(c => c.SanPham)
                .FirstOrDefaultAsync(d => d.Id == id && d.UserId == user.Id);

            if (DonHang == null) return RedirectToPage("/TaiKhoan/DonHang");

            if (!ModelState.IsValid) return Page();

            // Re-check
            if (DonHang.TrangThai != TrangThaiService.TrangThaiDonHang.DaGiao)
            {
                TempData["Error"] = "Trạng thái đơn không hợp lệ";
                return RedirectToPage("/TaiKhoan/DonHang");
            }

            var existed = await _context.KhieuNais.AnyAsync(k => k.DonHangId == id);
            if (existed)
            {
                TempData["Error"] = "Đơn đã có khiếu nại";
                return RedirectToPage("/TaiKhoan/KhieuNai/Index");
            }

            // === Upload ảnh ===
            var imageUrls = new List<string>();
            if (hinhAnh != null && hinhAnh.Any())
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "khieunai");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                foreach (var file in hinhAnh.Where(f => f != null && f.Length > 0).Take(3))
                {
                    if (file.Length > 5 * 1024 * 1024) continue;
                    var ext = Path.GetExtension(file.FileName).ToLower();
                    if (!new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" }.Contains(ext)) continue;

                    var fileName = $"kn_{DateTime.Now.Ticks}_{Guid.NewGuid():N}{ext}";
                    var filePath = Path.Combine(uploadsFolder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    imageUrls.Add($"/images/khieunai/{fileName}");
                }
            }

            // === Tạo khiếu nại ===
            var khieuNai = new Models.KhieuNai
            {
                DonHangId = id,
                UserId = user.Id,
                LyDoChinh = Input.LyDoChinh,
                MoTaChiTiet = Input.MoTaChiTiet,
                SoDienThoai = Input.SoDienThoai,
                HinhAnh = imageUrls.Any() ? string.Join(";", imageUrls) : null,
                TrangThai = "Chờ xử lý",
                NgayTao = DateTime.Now
            };
            _context.KhieuNais.Add(khieuNai);

            // Đổi trạng thái đơn → Khiếu nại
            var oldStatus = DonHang.TrangThai;
            DonHang.TrangThai = TrangThaiService.TrangThaiDonHang.KhieuNai;

            _context.LichSuTrangThais.Add(new LichSuTrangThai
            {
                LoaiDoiTuong = "DonHang",
                DoiTuongId = id,
                TrangThaiCu = oldStatus,
                TrangThaiMoi = TrangThaiService.TrangThaiDonHang.KhieuNai,
                LyDo = $"Khách báo cáo: {Input.LyDoChinh}",
                NguoiThucHien = "Khách hàng",
                NgayDoi = DateTime.Now
            });

            await _context.SaveChangesAsync();

            // Tạo thông báo
            await _thongBaoService.CreateAsync(
                userId: user.Id,
                tieuDe: $"Khiếu nại đơn #FS{id:D6} đã được gửi",
                noiDung: "Shop sẽ tiếp nhận và phản hồi trong 1-2 ngày làm việc.",
                link: $"/TaiKhoan/KhieuNai",
                icon: "fa-circle-exclamation",
                color: "#d84315",
                donHangId: id
            );

            TempData["Success"] = "Đã gửi khiếu nại thành công! Shop sẽ phản hồi sớm.";
            return RedirectToPage("/TaiKhoan/KhieuNai/Index");
        }
    }
}