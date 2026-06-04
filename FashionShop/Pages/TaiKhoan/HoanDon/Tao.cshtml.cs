using FashionShop.Data;
using FashionShop.Models;
using FashionShop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace FashionShop.Pages.TaiKhoan.HoanDon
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
        public int DaysRemainingToReturn { get; set; }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required(ErrorMessage = "Vui lòng chọn lý do")]
            public string LyDoChinh { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng mô tả chi tiết")]
            [StringLength(2000, MinimumLength = 10, ErrorMessage = "Mô tả tối thiểu 10 ký tự")]
            public string MoTaChiTiet { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng nhập số tài khoản")]
            [StringLength(50)]
            public string SoTaiKhoan { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng nhập tên chủ tài khoản")]
            [StringLength(100)]
            public string ChuTaiKhoan { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng chọn ngân hàng")]
            public string NganHang { get; set; } = string.Empty;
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

            if (DonHang.TrangThai != TrangThaiService.TrangThaiDonHang.HoanThanh)
            {
                TempData["Error"] = "Chỉ có thể hoàn đơn ở trạng thái 'Hoàn thành'";
                return RedirectToPage("/TaiKhoan/DonHang");
            }

            // Check thời hạn 7 ngày
            if (DonHang.NgayKhachXacNhan.HasValue)
            {
                var daysSince = (DateTime.Now - DonHang.NgayKhachXacNhan.Value).TotalDays;
                if (daysSince > 7)
                {
                    TempData["Error"] = "Đã quá thời hạn 7 ngày để yêu cầu hoàn đơn";
                    return RedirectToPage("/TaiKhoan/DonHang");
                }
                DaysRemainingToReturn = (int)(7 - daysSince);
            }

            // Check đã có yêu cầu chưa
            var existed = await _context.YeuCauHoanDons.AnyAsync(y => y.DonHangId == id);
            if (existed)
            {
                TempData["Error"] = "Đơn này đã có yêu cầu hoàn đang xử lý";
                return RedirectToPage("/TaiKhoan/HoanDon/Index");
            }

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

            // Re-validate
            if (DonHang.TrangThai != TrangThaiService.TrangThaiDonHang.HoanThanh)
            {
                TempData["Error"] = "Trạng thái đơn không hợp lệ";
                return RedirectToPage("/TaiKhoan/DonHang");
            }

            var existed = await _context.YeuCauHoanDons.AnyAsync(y => y.DonHangId == id);
            if (existed)
            {
                TempData["Error"] = "Đơn đã có yêu cầu hoàn";
                return RedirectToPage("/TaiKhoan/HoanDon/Index");
            }

            // Upload ảnh
            var imageUrls = new List<string>();
            if (hinhAnh != null && hinhAnh.Any())
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "hoandon");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                foreach (var file in hinhAnh.Where(f => f != null && f.Length > 0).Take(5))
                {
                    if (file.Length > 5 * 1024 * 1024) continue;
                    var ext = Path.GetExtension(file.FileName).ToLower();
                    if (!new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" }.Contains(ext)) continue;

                    var fileName = $"hd_{DateTime.Now.Ticks}_{Guid.NewGuid():N}{ext}";
                    var filePath = Path.Combine(uploadsFolder, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }
                    imageUrls.Add($"/images/hoandon/{fileName}");
                }
            }

            // Tạo YeuCauHoanDon
            var yc = new YeuCauHoanDon
            {
                DonHangId = id,
                UserId = user.Id,
                LyDoChinh = Input.LyDoChinh,
                MoTaChiTiet = Input.MoTaChiTiet,
                HinhAnh = imageUrls.Any() ? string.Join(";", imageUrls) : null,
                SoTaiKhoan = Input.SoTaiKhoan,
                ChuTaiKhoan = Input.ChuTaiKhoan,
                NganHang = Input.NganHang,
                TrangThai = TrangThaiService.TrangThaiHoanDon.ChoXuLy,
                NgayTao = DateTime.Now
            };
            _context.YeuCauHoanDons.Add(yc);

            // Đổi trạng thái đơn → Yêu cầu trả hàng
            var oldStatus = DonHang.TrangThai;
            DonHang.TrangThai = TrangThaiService.TrangThaiDonHang.YeuCauTraHang;

            _context.LichSuTrangThais.Add(new LichSuTrangThai
            {
                LoaiDoiTuong = "DonHang",
                DoiTuongId = id,
                TrangThaiCu = oldStatus,
                TrangThaiMoi = TrangThaiService.TrangThaiDonHang.YeuCauTraHang,
                LyDo = $"Khách yêu cầu hoàn đơn: {Input.LyDoChinh}",
                NguoiThucHien = "Khách hàng",
                NgayDoi = DateTime.Now
            });

            await _context.SaveChangesAsync();

            // Log riêng cho yêu cầu hoàn đơn
            _context.LichSuTrangThais.Add(new LichSuTrangThai
            {
                LoaiDoiTuong = "YeuCauHoanDon",
                DoiTuongId = yc.Id,
                TrangThaiCu = null,
                TrangThaiMoi = TrangThaiService.TrangThaiHoanDon.ChoXuLy,
                LyDo = $"Khách gửi yêu cầu: {Input.LyDoChinh}",
                NguoiThucHien = "Khách hàng",
                NgayDoi = DateTime.Now
            });
            await _context.SaveChangesAsync();

            // Thông báo cho khách
            await _thongBaoService.CreateAsync(
                userId: user.Id,
                tieuDe: $"Yêu cầu hoàn đơn #FS{id:D6} đang chờ xử lý",
                noiDung: "Shop sẽ phản hồi trong 1-2 ngày làm việc.",
                link: "/TaiKhoan/HoanDon",
                icon: "fa-rotate-left",
                color: "#e65100",
                donHangId: id
            );

            TempData["Success"] = "Đã gửi yêu cầu hoàn đơn! Shop sẽ phản hồi sớm.";
            return RedirectToPage("/TaiKhoan/HoanDon/Index");
        }
    }
}