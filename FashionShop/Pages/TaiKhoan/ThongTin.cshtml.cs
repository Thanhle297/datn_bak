using FashionShop.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace FashionShop.Pages.TaiKhoan
{
    [Authorize]
    public class ThongTinModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly FashionShopContext _context;

        public ThongTinModel(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            FashionShopContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        public IdentityUser? CurrentUser { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalSpent { get; set; }

        [BindProperty]
        public InfoInput InfoForm { get; set; } = new();

        [BindProperty]
        public PasswordInput PasswordForm { get; set; } = new();

        public string? Message { get; set; }
        public string? Error { get; set; }
        public string? ActiveTab { get; set; }

        public class InfoInput
        {
            [Required(ErrorMessage = "Vui lòng nhập email")]
            [EmailAddress(ErrorMessage = "Email không hợp lệ")]
            public string Email { get; set; } = string.Empty;

            [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
            public string? SoDienThoai { get; set; }
        }

        public class PasswordInput
        {
            [DataType(DataType.Password)]
            public string CurrentPassword { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            public string NewPassword { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) return RedirectToPage("/TaiKhoan/DangNhap");

            InfoForm.Email = CurrentUser.Email ?? "";
            InfoForm.SoDienThoai = CurrentUser.PhoneNumber ?? "";

            await LoadStatsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostInfoAsync()
        {
            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) return RedirectToPage("/TaiKhoan/DangNhap");

            ActiveTab = "info";
            await LoadStatsAsync();

            if (string.IsNullOrWhiteSpace(InfoForm.Email))
            {
                Error = "Vui lòng nhập email";
                return Page();
            }

            if (CurrentUser.Email != InfoForm.Email)
            {
                var existed = await _userManager.FindByEmailAsync(InfoForm.Email);
                if (existed != null && existed.Id != CurrentUser.Id)
                {
                    Error = "Email này đã được sử dụng bởi tài khoản khác";
                    return Page();
                }

                var setEmailResult = await _userManager.SetEmailAsync(CurrentUser, InfoForm.Email);
                if (!setEmailResult.Succeeded)
                {
                    Error = "Không thể cập nhật email";
                    return Page();
                }
                await _userManager.SetUserNameAsync(CurrentUser, InfoForm.Email);
            }

            CurrentUser.PhoneNumber = InfoForm.SoDienThoai;
            var updateResult = await _userManager.UpdateAsync(CurrentUser);

            if (updateResult.Succeeded)
            {
                Message = "✓ Cập nhật thông tin thành công!";
                await _signInManager.RefreshSignInAsync(CurrentUser);
            }
            else
            {
                Error = "Không thể cập nhật thông tin";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostMatKhauAsync()
        {
            CurrentUser = await _userManager.GetUserAsync(User);
            if (CurrentUser == null) return RedirectToPage("/TaiKhoan/DangNhap");

            ActiveTab = "password";
            await LoadStatsAsync();

            InfoForm.Email = CurrentUser.Email ?? "";
            InfoForm.SoDienThoai = CurrentUser.PhoneNumber ?? "";

            if (string.IsNullOrEmpty(PasswordForm.CurrentPassword))
            {
                Error = "Vui lòng nhập mật khẩu hiện tại";
                return Page();
            }
            if (string.IsNullOrEmpty(PasswordForm.NewPassword) || PasswordForm.NewPassword.Length < 6)
            {
                Error = "Mật khẩu mới phải có ít nhất 6 ký tự";
                return Page();
            }
            if (PasswordForm.NewPassword != PasswordForm.ConfirmPassword)
            {
                Error = "Mật khẩu xác nhận không khớp";
                return Page();
            }

            var changeResult = await _userManager.ChangePasswordAsync(
                CurrentUser, PasswordForm.CurrentPassword, PasswordForm.NewPassword);

            if (changeResult.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(CurrentUser);
                Message = "✓ Đổi mật khẩu thành công!";
                PasswordForm = new PasswordInput();
            }
            else
            {
                Error = "Mật khẩu hiện tại không đúng";
            }

            return Page();
        }

        private async Task LoadStatsAsync()
        {
            if (CurrentUser == null) return;

            var allOrders = await _context.DonHangs
                .Where(d => d.UserId == CurrentUser.Id
                    && d.TrangThai != "Hủy"
                    && d.TrangThai != "Đã hoàn tiền")
                .ToListAsync();

            // Số đơn hàng: tất cả đơn (trừ Hủy + Hoàn tiền)
            TotalOrders = allOrders.Count;

            // Đã chi tiêu: tính đơn "Đã giao" + "Hoàn thành"
            TotalSpent = allOrders
                .Where(o => o.TrangThai == "Đã giao" || o.TrangThai == "Hoàn thành")
                .Sum(o => o.TongTien);
        }
    }
}