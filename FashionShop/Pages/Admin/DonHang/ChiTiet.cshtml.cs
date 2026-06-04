using FashionShop.Data;
using FashionShop.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.DonHang
{
    public class ChiTietModel : PageModel
    {
        private readonly FashionShopContext _context;
        private readonly TrangThaiService _trangThaiService;
        private readonly UserManager<IdentityUser> _userManager;

        public ChiTietModel(
            FashionShopContext context,
            TrangThaiService trangThaiService,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _trangThaiService = trangThaiService;
            _userManager = userManager;
        }

        public Models.DonHang DonHang { get; set; } = new();
        public List<Models.LichSuTrangThai> LichSu { get; set; } = new();
        public List<string> AllowedNextStates { get; set; } = new();
        public bool IsLocked { get; set; }
        public double? HoursRemainingForUndo { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var dh = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(c => c.SanPham)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (dh == null) return RedirectToPage("Index");

            DonHang = dh;
            LichSu = await _trangThaiService.GetHistoryAsync("DonHang", id);
            AllowedNextStates = _trangThaiService.GetAllowedNextStates(DonHang.TrangThai);
            IsLocked = await _trangThaiService.IsLockedAsync(id);
            HoursRemainingForUndo = await _trangThaiService.GetHoursRemainingForUndoAsync(id);

            return Page();
        }

        // ═══════════════════════════════════════════
        // ACTION: XÁC NHẬN ĐƠN HÀNG
        // ═══════════════════════════════════════════
        public async Task<IActionResult> OnPostXacNhanAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var (success, message) = await _trangThaiService.UpdateDonHangStatusAsync(
                id,
                TrangThaiService.TrangThaiDonHang.DaXacNhan,
                lyDo: null,
                nguoiThucHien: user?.Email
            );

            TempData[success ? "Success" : "Error"] = message;
            return RedirectToPage(new { id });
        }

        // ═══════════════════════════════════════════
        // ACTION: BẮT ĐẦU GIAO HÀNG
        // ═══════════════════════════════════════════
        public async Task<IActionResult> OnPostBatDauGiaoAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var (success, message) = await _trangThaiService.UpdateDonHangStatusAsync(
                id,
                TrangThaiService.TrangThaiDonHang.DangGiao,
                nguoiThucHien: user?.Email
            );

            TempData[success ? "Success" : "Error"] = message;
            return RedirectToPage(new { id });
        }

        // ═══════════════════════════════════════════
        // ACTION: ĐÁNH DẤU ĐÃ GIAO
        // ═══════════════════════════════════════════
        public async Task<IActionResult> OnPostDaGiaoAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var (success, message) = await _trangThaiService.UpdateDonHangStatusAsync(
                id,
                TrangThaiService.TrangThaiDonHang.DaGiao,
                nguoiThucHien: user?.Email
            );

            TempData[success ? "Success" : "Error"] = message;
            return RedirectToPage(new { id });
        }

        // ═══════════════════════════════════════════
        // ACTION: GIAO THẤT BẠI
        // ═══════════════════════════════════════════
        public async Task<IActionResult> OnPostGiaoThatBaiAsync(int id, string? lyDo)
        {
            if (string.IsNullOrWhiteSpace(lyDo))
            {
                TempData["Error"] = "Vui lòng nhập lý do giao thất bại";
                return RedirectToPage(new { id });
            }

            var user = await _userManager.GetUserAsync(User);
            var (success, message) = await _trangThaiService.UpdateDonHangStatusAsync(
                id,
                TrangThaiService.TrangThaiDonHang.GiaoThatBai,
                lyDo: lyDo,
                nguoiThucHien: user?.Email
            );

            TempData[success ? "Success" : "Error"] = message;
            return RedirectToPage(new { id });
        }

        // ═══════════════════════════════════════════
        // ACTION: HỦY ĐƠN
        // ═══════════════════════════════════════════
        public async Task<IActionResult> OnPostHuyAsync(int id, string? lyDo)
        {
            if (string.IsNullOrWhiteSpace(lyDo))
            {
                TempData["Error"] = "Vui lòng nhập lý do hủy đơn";
                return RedirectToPage(new { id });
            }

            var user = await _userManager.GetUserAsync(User);
            var (success, message) = await _trangThaiService.UpdateDonHangStatusAsync(
                id,
                TrangThaiService.TrangThaiDonHang.Huy,
                lyDo: lyDo,
                nguoiThucHien: user?.Email
            );

            TempData[success ? "Success" : "Error"] = message;
            return RedirectToPage(new { id });
        }

        // ═══════════════════════════════════════════
        // ACTION: ĐẢO TRẠNG THÁI (UNDO 24h)
        // ═══════════════════════════════════════════
        public async Task<IActionResult> OnPostDaoTrangThaiAsync(int id, string? lyDo)
        {
            if (string.IsNullOrWhiteSpace(lyDo))
            {
                TempData["Error"] = "Vui lòng nhập lý do đảo trạng thái";
                return RedirectToPage(new { id });
            }

            var user = await _userManager.GetUserAsync(User);
            // Đảo từ "Đã giao" về "Đang giao"
            var (success, message) = await _trangThaiService.UpdateDonHangStatusAsync(
                id,
                TrangThaiService.TrangThaiDonHang.DangGiao,
                lyDo: $"[ĐẢO TRẠNG THÁI] {lyDo}",
                nguoiThucHien: user?.Email,
                skipValidation: true  // Bypass state machine check
            );

            TempData[success ? "Success" : "Error"] = message;
            return RedirectToPage(new { id });
        }
    }
}