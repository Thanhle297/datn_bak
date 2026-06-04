using FashionShop.Data;
using FashionShop.Models;
using FashionShop.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.KhieuNai
{
    public class ChiTietModel : PageModel
    {
        private readonly FashionShopContext _context;
        private readonly TrangThaiService _trangThaiService;
        private readonly ThongBaoService _thongBaoService;
        private readonly UserManager<IdentityUser> _userManager;

        public ChiTietModel(
            FashionShopContext context,
            TrangThaiService trangThaiService,
            ThongBaoService thongBaoService,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _trangThaiService = trangThaiService;
            _thongBaoService = thongBaoService;
            _userManager = userManager;
        }

        public Models.KhieuNai KhieuNai { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var kn = await _context.KhieuNais
                .Include(k => k.DonHang)
                    .ThenInclude(d => d!.ChiTietDonHangs)
                        .ThenInclude(c => c.SanPham)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (kn == null) return RedirectToPage("Index");
            KhieuNai = kn;
            return Page();
        }

        // ═══ ĐÃ GIẢI QUYẾT ═══
        public async Task<IActionResult> OnPostGiaiQuyetAsync(int id, string? phanHoi)
        {
            if (string.IsNullOrWhiteSpace(phanHoi))
            {
                TempData["Error"] = "Vui lòng nhập phản hồi cho khách";
                return RedirectToPage(new { id });
            }

            var kn = await _context.KhieuNais.Include(k => k.DonHang).FirstOrDefaultAsync(k => k.Id == id);
            if (kn == null) return RedirectToPage("Index");

            var user = await _userManager.GetUserAsync(User);

            // Update khiếu nại
            kn.TrangThai = "Đã giải quyết";
            kn.PhanHoiAdmin = phanHoi;
            kn.NgayXuLy = DateTime.Now;

            // Update đơn hàng → Hoàn thành
            if (kn.DonHang != null)
            {
                var oldStatus = kn.DonHang.TrangThai;
                kn.DonHang.TrangThai = TrangThaiService.TrangThaiDonHang.HoanThanh;
                kn.DonHang.KhachDaXacNhan = true;
                kn.DonHang.NgayKhachXacNhan = DateTime.Now;

                _context.LichSuTrangThais.Add(new LichSuTrangThai
                {
                    LoaiDoiTuong = "DonHang",
                    DoiTuongId = kn.DonHangId,
                    TrangThaiCu = oldStatus,
                    TrangThaiMoi = TrangThaiService.TrangThaiDonHang.HoanThanh,
                    LyDo = $"Admin giải quyết khiếu nại: {phanHoi}",
                    NguoiThucHien = user?.Email ?? "Admin",
                    NgayDoi = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();

            // Thông báo khách
            await _thongBaoService.CreateAsync(
                userId: kn.UserId,
                tieuDe: $"Khiếu nại #KN{kn.Id:D5} đã được giải quyết",
                noiDung: phanHoi,
                link: "/TaiKhoan/KhieuNai",
                icon: "fa-circle-check",
                color: "#2e7d32",
                donHangId: kn.DonHangId
            );

            TempData["Success"] = "Đã giải quyết khiếu nại và đơn hàng đã chuyển sang Hoàn thành";
            return RedirectToPage(new { id });
        }

        // ═══ ĐỒNG Ý HOÀN TIỀN ═══
        public async Task<IActionResult> OnPostHoanTienAsync(int id, string? phanHoi)
        {
            if (string.IsNullOrWhiteSpace(phanHoi))
            {
                TempData["Error"] = "Vui lòng nhập ghi chú hoàn tiền";
                return RedirectToPage(new { id });
            }

            var kn = await _context.KhieuNais
                .Include(k => k.DonHang)
                    .ThenInclude(d => d!.ChiTietDonHangs)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (kn == null) return RedirectToPage("Index");

            var user = await _userManager.GetUserAsync(User);

            // Update khiếu nại
            kn.TrangThai = "Đã hoàn tiền";
            kn.PhanHoiAdmin = phanHoi;
            kn.NgayXuLy = DateTime.Now;

            // Update đơn → Đã hoàn tiền + hoàn kho
            if (kn.DonHang != null)
            {
                var oldStatus = kn.DonHang.TrangThai;
                kn.DonHang.TrangThai = TrangThaiService.TrangThaiDonHang.DaHoanTien;

                // Hoàn kho
                foreach (var ct in kn.DonHang.ChiTietDonHangs)
                {
                    var sp = await _context.SanPhams.FirstOrDefaultAsync(s => s.Id == ct.SanPhamId);
                    if (sp != null) sp.SoLuongTon += ct.SoLuong;
                }

                _context.LichSuTrangThais.Add(new LichSuTrangThai
                {
                    LoaiDoiTuong = "DonHang",
                    DoiTuongId = kn.DonHangId,
                    TrangThaiCu = oldStatus,
                    TrangThaiMoi = TrangThaiService.TrangThaiDonHang.DaHoanTien,
                    LyDo = $"Admin đồng ý hoàn tiền từ khiếu nại: {phanHoi}",
                    NguoiThucHien = user?.Email ?? "Admin",
                    NgayDoi = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();

            // Thông báo khách
            await _thongBaoService.CreateAsync(
                userId: kn.UserId,
                tieuDe: $"Đã hoàn tiền cho khiếu nại #KN{kn.Id:D5}",
                noiDung: $"Khoản tiền {kn.DonHang?.TongTien.ToString("N0")}₫ đã được hoàn về tài khoản của bạn. {phanHoi}",
                link: "/TaiKhoan/KhieuNai",
                icon: "fa-money-bill-transfer",
                color: "#00695c",
                donHangId: kn.DonHangId
            );

            TempData["Success"] = "Đã hoàn tiền và cập nhật trạng thái đơn hàng";
            return RedirectToPage(new { id });
        }
    }
}