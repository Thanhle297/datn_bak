using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace FashionShop.Pages.Admin
{
    public class TaiKhoanCuaToiModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public TaiKhoanCuaToiModel(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        [BindProperty]
        public PasswordModel Password { get; set; } = new();

        public string CurrentEmail { get; set; } = string.Empty;

        public class InputModel
        {
            [Required(ErrorMessage = "Vui lòng nhập email")]
            [EmailAddress(ErrorMessage = "Email không hợp lệ")]
            public string Email { get; set; } = string.Empty;

            [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
            public string? PhoneNumber { get; set; }
        }

        public class PasswordModel
        {
            [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
            [DataType(DataType.Password)]
            public string CurrentPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
            [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu mới phải có ít nhất 6 ký tự")]
            [DataType(DataType.Password)]
            public string NewPassword { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Compare("NewPassword", ErrorMessage = "Mật khẩu xác nhận không khớp")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            Input.Email = user.Email ?? "";
            Input.PhoneNumber = user.PhoneNumber;
            CurrentEmail = user.Email ?? "";

            return Page();
        }

        // CẬP NHẬT THÔNG TIN
        public async Task<IActionResult> OnPostThongTinAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            CurrentEmail = user.Email ?? "";

            // Chỉ validate phần Input
            ModelState.Clear();
            TryValidateModel(Input, nameof(Input));

            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Cập nhật email nếu thay đổi
            if (user.Email != Input.Email)
            {
                user.Email = Input.Email;
                user.UserName = Input.Email;
                user.NormalizedEmail = Input.Email.ToUpper();
                user.NormalizedUserName = Input.Email.ToUpper();
            }

            user.PhoneNumber = Input.PhoneNumber;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                TempData["Success"] = "Cập nhật thông tin thành công!";
                return RedirectToPage();
            }

            TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));
            return Page();
        }

        // ĐỔI MẬT KHẨU
        public async Task<IActionResult> OnPostMatKhauAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            Input.Email = user.Email ?? "";
            Input.PhoneNumber = user.PhoneNumber;
            CurrentEmail = user.Email ?? "";

            // Chỉ validate phần Password
            ModelState.Clear();
            TryValidateModel(Password, nameof(Password));

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var result = await _userManager.ChangePasswordAsync(
                user, Password.CurrentPassword, Password.NewPassword);

            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                TempData["Success"] = "Đổi mật khẩu thành công!";
                return RedirectToPage();
            }

            // Dịch lỗi
            foreach (var error in result.Errors)
            {
                TempData["Error"] = TranslateError(error.Code, error.Description);
            }
            return Page();
        }

        private string TranslateError(string code, string defaultMsg)
        {
            return code switch
            {
                "PasswordMismatch" => "Mật khẩu hiện tại không đúng.",
                "PasswordTooShort" => "Mật khẩu mới quá ngắn (tối thiểu 6 ký tự).",
                "PasswordRequiresNonAlphanumeric" => "Mật khẩu phải chứa ký tự đặc biệt.",
                "PasswordRequiresDigit" => "Mật khẩu phải chứa số.",
                _ => defaultMsg
            };
        }
    }
}