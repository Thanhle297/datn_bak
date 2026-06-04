using FashionShop.Data;
using FashionShop.Models;
using FashionShop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.DatHang
{
    [Authorize]
    public class ThanhCongModel : PageModel
    {
        private readonly FashionShopContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly TrangThaiService _trangThaiService;

        public ThanhCongModel(
            FashionShopContext context,
            UserManager<IdentityUser> userManager,
            TrangThaiService trangThaiService)
        {
            _context = context;
            _userManager = userManager;
            _trangThaiService = trangThaiService;
        }

        public DonHang? DonHang { get; set; }
        public HashSet<int> ReviewedProductIds { get; set; } = new();
        public List<LichSuTrangThai> LichSu { get; set; } = new();
        public double? DaysRemainingForConfirm { get; set; }
        public bool HasKhieuNai { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Index");

            // ⏰ Thử auto-confirm nếu đã quá 3 ngày
            await _trangThaiService.TryAutoConfirmAsync(id);

            DonHang = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.SanPham)
                .FirstOrDefaultAsync(d => d.Id == id && d.UserId == user.Id);

            if (DonHang != null)
            {
                var reviewedIds = await _context.DanhGias
                    .Where(d => d.UserId == user.Id && d.DonHangId == DonHang.Id)
                    .Select(d => d.SanPhamId)
                    .ToListAsync();
                ReviewedProductIds = new HashSet<int>(reviewedIds);

                LichSu = await _trangThaiService.GetHistoryAsync("DonHang", DonHang.Id);

                if (DonHang.TrangThai == TrangThaiService.TrangThaiDonHang.DaGiao)
                {
                    DaysRemainingForConfirm = await _trangThaiService.GetDaysRemainingForConfirmAsync(DonHang.Id);
                }

                HasKhieuNai = await _context.KhieuNais
                    .AnyAsync(k => k.DonHangId == DonHang.Id);
            }

            return Page();
        }

        // ═══════════════════════════════════════════
        // KHÁCH XÁC NHẬN ĐÃ NHẬN HÀNG
        // ═══════════════════════════════════════════
        public async Task<IActionResult> OnPostXacNhanNhanHangAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            var (success, message) = await _trangThaiService.KhachXacNhanNhanHangAsync(id, user.Id);

            TempData[success ? "Success" : "Error"] = message;
            return RedirectToPage(new { id });
        }
    }
}