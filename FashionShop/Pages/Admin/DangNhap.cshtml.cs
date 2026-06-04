using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace FashionShop.Pages.Admin
{
    [AllowAnonymous]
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

        public string? ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Vui lòng nhập email")]
            [EmailAddress(ErrorMessage = "Email không hợp lệ")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnGetAsync(string? accessDenied = null)
        {
            if (accessDenied == "1")
            {
                ErrorMessage = "Bạn không có quyền truy cập khu vực Admin.";
            }

            // Nếu đã là Admin → vào thẳng dashboard
            if (User.Identity?.IsAuthenticated == true)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser != null && await _userManager.IsInRoleAsync(currentUser, "Admin"))
                {
                    return RedirectToPage("/Admin/Dashboard");
                }
                // Nếu là khách hàng → đăng xuất trước rồi cho login lại
                await _signInManager.SignOutAsync();
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            var user = await _userManager.FindByEmailAsync(Input.Email);
            if (user == null)
            {
                ErrorMessage = "Email hoặc mật khẩu không đúng.";
                return Page();
            }

            // ✅ CHỈ CHO PHÉP ADMIN ĐĂNG NHẬP Ở TRANG NÀY
            if (!await _userManager.IsInRoleAsync(user, "Admin"))
            {
                ErrorMessage = "⚠️ Tài khoản này không có quyền Admin.";
                return Page();
            }

            // Đăng xuất phiên cũ (nếu có) để tránh conflict
            await _signInManager.SignOutAsync();

            var result = await _signInManager.PasswordSignInAsync(
                user.UserName!, Input.Password, isPersistent: false, lockoutOnFailure: false);

            if (result.Succeeded) return RedirectToPage("/Admin/Dashboard");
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