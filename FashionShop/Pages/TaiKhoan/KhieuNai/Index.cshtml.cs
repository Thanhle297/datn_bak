using FashionShop.Data;
using FashionShop.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.TaiKhoan.KhieuNai
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly FashionShopContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public IndexModel(FashionShopContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public List<Models.KhieuNai> KhieuNais { get; set; } = new();

        public async Task OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return;

            KhieuNais = await _context.KhieuNais
                .Include(k => k.DonHang)
                .Where(k => k.UserId == user.Id)
                .OrderByDescending(k => k.NgayTao)
                .ToListAsync();
        }
    }
}