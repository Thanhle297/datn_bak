using FashionShop.Data;
using FashionShop.Models;
using FashionShop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.TaiKhoan.HoanDon
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly FashionShopContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly TrangThaiService _trangThaiService;

        public IndexModel(
            FashionShopContext context,
            UserManager<IdentityUser> userManager,
            TrangThaiService trangThaiService)
        {
            _context = context;
            _userManager = userManager;
            _trangThaiService = trangThaiService;
        }

        public List<YeuCauHoanDon> YeuCaus { get; set; } = new();
        public Dictionary<int, List<LichSuTrangThai>> LichSuMap { get; set; } = new();

        public async Task OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return;

            YeuCaus = await _context.YeuCauHoanDons
                .Include(y => y.DonHang)
                .Where(y => y.UserId == user.Id)
                .OrderByDescending(y => y.NgayTao)
                .ToListAsync();

            foreach (var yc in YeuCaus)
            {
                LichSuMap[yc.Id] = await _trangThaiService.GetHistoryAsync("YeuCauHoanDon", yc.Id);
            }
        }
    }
}