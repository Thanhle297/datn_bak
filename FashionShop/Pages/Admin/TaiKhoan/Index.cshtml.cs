using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.TaiKhoan
{
    public class IndexModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;

        public IndexModel(UserManager<IdentityUser> userManager)
        {
            _userManager = userManager;
        }

        public List<IdentityUser> Users { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        public async Task OnGetAsync()
        {
            var query = _userManager.Users.AsQueryable();

            if (!string.IsNullOrEmpty(Search))
            {
                query = query.Where(u => u.Email!.Contains(Search));
            }

            Users = await query.ToListAsync();
        }

        public async Task<IActionResult> OnPostKhoaAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user != null)
            {
                // Bật chế độ khoá cho tài khoản này
                if (!user.LockoutEnabled)
                {
                    user.LockoutEnabled = true;
                    await _userManager.UpdateAsync(user);
                }

                // Set ngày hết khoá = 100 năm sau (coi như vĩnh viễn)
                await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.Now.AddYears(100));
                await _userManager.UpdateSecurityStampAsync(user);

                TempData["Success"] = "Đã khoá tài khoản thành công!";
            }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostMoKhoaAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user != null)
            {
                await _userManager.SetLockoutEndDateAsync(user, null);
            }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostXoaAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user != null)
            {
                await _userManager.DeleteAsync(user);
            }
            return RedirectToPage();
        }
    }
}