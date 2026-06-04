using FashionShop.Data;
using FashionShop.Models;
using FashionShop.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.HoanDon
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

        public YeuCauHoanDon YeuCau { get; set; } = new();
        public List<LichSuTrangThai> LichSu { get; set; } = new();
        public List<string> AllowedNextStates { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var yc = await _context.YeuCauHoanDons
                .Include(y => y.DonHang)
                    .ThenInclude(d => d!.ChiTietDonHangs)
                        .ThenInclude(c => c.SanPham)
                .FirstOrDefaultAsync(y => y.Id == id);

            if (yc == null) return RedirectToPage("Index");
            YeuCau = yc;
            LichSu = await _trangThaiService.GetHistoryAsync("YeuCauHoanDon", id);
            AllowedNextStates = _trangThaiService.GetAllowedNextHoanDonStates(yc.TrangThai);

            return Page();
        }

        // ═══ HELPER: Update trạng thái + log ═══
        private async Task UpdateStatusInternal(YeuCauHoanDon yc, string newStatus, string lyDo, string nguoiThucHien)
        {
            var oldStatus = yc.TrangThai;
            yc.TrangThai = newStatus;
            yc.NgayXuLy = DateTime.Now;

            _context.LichSuTrangThais.Add(new LichSuTrangThai
            {
                LoaiDoiTuong = "YeuCauHoanDon",
                DoiTuongId = yc.Id,
                TrangThaiCu = oldStatus,
                TrangThaiMoi = newStatus,
                LyDo = lyDo,
                NguoiThucHien = nguoiThucHien,
                NgayDoi = DateTime.Now
            });
        }

        // ═══ DUYỆT YÊU CẦU ═══
        public async Task<IActionResult> OnPostDuyetAsync(int id, string? huongDan)
        {
            if (string.IsNullOrWhiteSpace(huongDan))
            {
                TempData["Error"] = "Vui lòng nhập hướng dẫn gửi hàng cho khách";
                return RedirectToPage(new { id });
            }

            var yc = await _context.YeuCauHoanDons.Include(y => y.DonHang).FirstOrDefaultAsync(y => y.Id == id);
            if (yc == null) return RedirectToPage("Index");

            var user = await _userManager.GetUserAsync(User);
            yc.HuongDanGuiHang = huongDan;
            await UpdateStatusInternal(yc, TrangThaiService.TrangThaiHoanDon.DaDuyet, "Admin duyệt yêu cầu hoàn đơn", user?.Email ?? "Admin");

            await _context.SaveChangesAsync();

            // Thông báo khách
            await _thongBaoService.CreateAsync(
                userId: yc.UserId,
                tieuDe: $"Yêu cầu hoàn đơn #HD{yc.Id:D5} đã được duyệt",
                noiDung: "Vui lòng gửi hàng về shop theo hướng dẫn trong yêu cầu.",
                link: "/TaiKhoan/HoanDon",
                icon: "fa-circle-check",
                color: "#1565c0",
                donHangId: yc.DonHangId
            );

            TempData["Success"] = "Đã duyệt yêu cầu và gửi hướng dẫn cho khách";
            return RedirectToPage(new { id });
        }

        // ═══ ĐÃ NHẬN HÀNG TỪ KHÁCH ═══
        public async Task<IActionResult> OnPostNhanHangAsync(int id, string? ghiChu)
        {
            var yc = await _context.YeuCauHoanDons.Include(y => y.DonHang).FirstOrDefaultAsync(y => y.Id == id);
            if (yc == null) return RedirectToPage("Index");

            var user = await _userManager.GetUserAsync(User);
            await UpdateStatusInternal(yc, TrangThaiService.TrangThaiHoanDon.DaNhanHang,
                $"Đã nhận hàng từ khách. {ghiChu ?? ""}".Trim(), user?.Email ?? "Admin");

            await _context.SaveChangesAsync();

            await _thongBaoService.CreateAsync(
                userId: yc.UserId,
                tieuDe: $"Shop đã nhận hàng - Yêu cầu #HD{yc.Id:D5}",
                noiDung: "Shop sẽ xử lý hoàn tiền trong 1-2 ngày làm việc.",
                link: "/TaiKhoan/HoanDon",
                icon: "fa-box-archive",
                color: "#6a1b9a",
                donHangId: yc.DonHangId
            );

            TempData["Success"] = "Đã ghi nhận nhận hàng từ khách";
            return RedirectToPage(new { id });
        }

        // ═══ XÁC NHẬN HOÀN TIỀN ═══
        public async Task<IActionResult> OnPostHoanTienAsync(int id, string? ghiChu)
        {
            if (string.IsNullOrWhiteSpace(ghiChu))
            {
                TempData["Error"] = "Vui lòng nhập ghi chú hoàn tiền";
                return RedirectToPage(new { id });
            }

            var yc = await _context.YeuCauHoanDons
                .Include(y => y.DonHang)
                    .ThenInclude(d => d!.ChiTietDonHangs)
                .FirstOrDefaultAsync(y => y.Id == id);
            if (yc == null) return RedirectToPage("Index");

            var user = await _userManager.GetUserAsync(User);

            // Hoàn tồn kho
            if (yc.DonHang != null)
            {
                foreach (var ct in yc.DonHang.ChiTietDonHangs)
                {
                    var sp = await _context.SanPhams.FirstOrDefaultAsync(s => s.Id == ct.SanPhamId);
                    if (sp != null) sp.SoLuongTon += ct.SoLuong;
                }

                // Đổi trạng thái đơn
                var oldOrderStatus = yc.DonHang.TrangThai;
                yc.DonHang.TrangThai = TrangThaiService.TrangThaiDonHang.DaHoanTien;

                _context.LichSuTrangThais.Add(new LichSuTrangThai
                {
                    LoaiDoiTuong = "DonHang",
                    DoiTuongId = yc.DonHangId,
                    TrangThaiCu = oldOrderStatus,
                    TrangThaiMoi = TrangThaiService.TrangThaiDonHang.DaHoanTien,
                    LyDo = $"Hoàn tiền từ yêu cầu #HD{yc.Id:D5}",
                    NguoiThucHien = user?.Email ?? "Admin",
                    NgayDoi = DateTime.Now
                });
            }

            yc.PhanHoiAdmin = ghiChu;
            await UpdateStatusInternal(yc, TrangThaiService.TrangThaiHoanDon.DaHoanTien, ghiChu, user?.Email ?? "Admin");

            await _context.SaveChangesAsync();

            await _thongBaoService.CreateAsync(
                userId: yc.UserId,
                tieuDe: $"Đã hoàn {yc.DonHang?.TongTien.ToString("N0")}₫ cho yêu cầu #HD{yc.Id:D5}",
                noiDung: ghiChu,
                link: "/TaiKhoan/HoanDon",
                icon: "fa-money-bill-transfer",
                color: "#00695c",
                donHangId: yc.DonHangId
            );

            TempData["Success"] = "Đã xác nhận hoàn tiền + hoàn tồn kho";
            return RedirectToPage(new { id });
        }

        // ═══ TỪ CHỐI ═══
        public async Task<IActionResult> OnPostTuChoiAsync(int id, string? lyDo)
        {
            if (string.IsNullOrWhiteSpace(lyDo))
            {
                TempData["Error"] = "Vui lòng nhập lý do từ chối";
                return RedirectToPage(new { id });
            }

            var yc = await _context.YeuCauHoanDons.Include(y => y.DonHang).FirstOrDefaultAsync(y => y.Id == id);
            if (yc == null) return RedirectToPage("Index");

            var user = await _userManager.GetUserAsync(User);
            yc.PhanHoiAdmin = lyDo;
            await UpdateStatusInternal(yc, TrangThaiService.TrangThaiHoanDon.TuChoi, lyDo, user?.Email ?? "Admin");

            // Trả đơn về Hoàn thành
            if (yc.DonHang != null && yc.DonHang.TrangThai == TrangThaiService.TrangThaiDonHang.YeuCauTraHang)
            {
                var oldOrderStatus = yc.DonHang.TrangThai;
                yc.DonHang.TrangThai = TrangThaiService.TrangThaiDonHang.HoanThanh;

                _context.LichSuTrangThais.Add(new LichSuTrangThai
                {
                    LoaiDoiTuong = "DonHang",
                    DoiTuongId = yc.DonHangId,
                    TrangThaiCu = oldOrderStatus,
                    TrangThaiMoi = TrangThaiService.TrangThaiDonHang.HoanThanh,
                    LyDo = $"Yêu cầu hoàn đơn #HD{yc.Id:D5} bị từ chối",
                    NguoiThucHien = user?.Email ?? "Admin",
                    NgayDoi = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();

            await _thongBaoService.CreateAsync(
                userId: yc.UserId,
                tieuDe: $"Yêu cầu hoàn đơn #HD{yc.Id:D5} bị từ chối",
                noiDung: lyDo,
                link: "/TaiKhoan/HoanDon",
                icon: "fa-circle-xmark",
                color: "#c62828",
                donHangId: yc.DonHangId
            );

            TempData["Success"] = "Đã từ chối yêu cầu";
            return RedirectToPage(new { id });
        }
    }
}