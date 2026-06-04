using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FashionShop.Pages.Admin
{
    [AllowAnonymous]
    public class DangXuatModel : PageModel
    {
        private readonly SignInManager<IdentityUser> _signInManager;

        public DangXuatModel(SignInManager<IdentityUser> signInManager)
        {
            _signInManager = signInManager;
        }

        public IActionResult OnGet() => RedirectToPage("/Admin/DangNhap");

        public async Task<IActionResult> OnPostAsync()
        {
            await _signInManager.SignOutAsync();
            return RedirectToPage("/Admin/DangNhap"); // Về trang đăng nhập admin
        }
    }
}