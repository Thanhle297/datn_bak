using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace FashionShop.Pages.TaiKhoan
{
    public class DangKyModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public DangKyModel(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public List<string> Errors { get; set; } = new();
        public bool AccountExists { get; set; } = false;

        public class InputModel
        {
            [Required(ErrorMessage = "Vui lòng nhập email")]
            [EmailAddress(ErrorMessage = "Email không hợp lệ")]
            public string Email { get; set; } = string.Empty;

            [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
            public string? PhoneNumber { get; set; }

            [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
            [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public IActionResult OnGet()
        {
            // Nếu đã đăng nhập thì về trang chủ
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToPage("/Index");
            }
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            // ✅ KIỂM TRA EMAIL ĐÃ TỒN TẠI
            var existingUser = await _userManager.FindByEmailAsync(Input.Email);
            if (existingUser != null)
            {
                AccountExists = true;
                Errors.Add($"⚠️ Tài khoản với email \"{Input.Email}\" đã tồn tại! Vui lòng dùng email khác hoặc đăng nhập.");
                return Page();
            }

            var user = new IdentityUser
            {
                UserName = Input.Email,
                Email = Input.Email,
                PhoneNumber = Input.PhoneNumber
            };

            var result = await _userManager.CreateAsync(user, Input.Password);

            if (result.Succeeded)
            {
                await _signInManager.SignInAsync(user, isPersistent: false);
                return RedirectToPage("/Index");
            }

            // Dịch lỗi sang tiếng Việt
            foreach (var error in result.Errors)
            {
                if (error.Code == "DuplicateUserName" || error.Code == "DuplicateEmail")
                {
                    AccountExists = true;
                }
                Errors.Add(TranslateError(error.Code, error.Description));
            }
            return Page();
        }

        private string TranslateError(string code, string defaultMsg)
        {
            return code switch
            {
                "DuplicateUserName" => "Email này đã được sử dụng.",
                "DuplicateEmail" => "Email này đã được sử dụng.",
                "PasswordTooShort" => "Mật khẩu quá ngắn (tối thiểu 6 ký tự).",
                "PasswordRequiresNonAlphanumeric" => "Mật khẩu phải chứa ít nhất 1 ký tự đặc biệt.",
                "PasswordRequiresDigit" => "Mật khẩu phải chứa ít nhất 1 số.",
                "PasswordRequiresLower" => "Mật khẩu phải chứa ít nhất 1 chữ thường.",
                "PasswordRequiresUpper" => "Mật khẩu phải chứa ít nhất 1 chữ hoa.",
                "InvalidEmail" => "Email không hợp lệ.",
                _ => defaultMsg
            };
        }
    }
}