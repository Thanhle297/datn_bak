using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FashionShop.Pages.TaiKhoan
{
    public class DangXuatModel : PageModel
    {
        private readonly SignInManager<IdentityUser> _signInManager;

        public DangXuatModel(SignInManager<IdentityUser> signInManager)
        {
            _signInManager = signInManager;
        }

        public IActionResult OnGet() => RedirectToPage("/Index");

        public async Task<IActionResult> OnPostAsync()
        {
            await _signInManager.SignOutAsync();
            return RedirectToPage("/Index"); // Luôn về trang chủ khách
        }
    }
}