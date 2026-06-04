using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace FashionShop.Pages.TaiKhoan
{
    public class DangNhapModel : PageModel
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;

        public DangNhapModel(
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? ReturnUrl { get; set; }
        public string? ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Vui lòng nhập email")]
            [EmailAddress(ErrorMessage = "Email không hợp lệ")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;

            public bool RememberMe { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(string? returnUrl = null, string? locked = null)
        {
            if (locked == "1")
            {
                ErrorMessage = "⚠️ Tài khoản của bạn đã bị Admin khoá. Vui lòng liên hệ Admin để được hỗ trợ.";
            }
            else if (User.Identity?.IsAuthenticated == true)
            {
                var currentUser = await _userManager.GetUserAsync(User);

                // Nếu là Admin đang login → tự đăng xuất để cho phép login khách
                if (currentUser != null && await _userManager.IsInRoleAsync(currentUser, "Admin"))
                {
                    await _signInManager.SignOutAsync();
                }
                else
                {
                    // Khách hàng đã đăng nhập → về trang chủ
                    return RedirectToPage("/Index");
                }
            }

            ReturnUrl = returnUrl;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");

            if (!ModelState.IsValid) return Page();

            var user = await _userManager.FindByEmailAsync(Input.Email);
            if (user == null)
            {
                ErrorMessage = "Email hoặc mật khẩu không đúng.";
                return Page();
            }

            // ❌ CHẶN ADMIN ĐĂNG NHẬP TỪ TRANG KHÁCH
            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                ErrorMessage = "Email hoặc mật khẩu không đúng.";
                return Page();
            }

            var result = await _signInManager.PasswordSignInAsync(
                user.UserName!, Input.Password, Input.RememberMe, lockoutOnFailure: false);

            if (result.Succeeded) return LocalRedirect(returnUrl);
            if (result.IsLockedOut)
            {
                ErrorMessage = "Tài khoản đã bị khoá.";
                return Page();
            }

            ErrorMessage = "Email hoặc mật khẩu không đúng.";
            return Page();
        }
    }
}