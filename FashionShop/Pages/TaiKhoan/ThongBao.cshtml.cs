using FashionShop.Models;
using FashionShop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FashionShop.Pages.TaiKhoan
{
    [Authorize]
    public class ThongBaoModel : PageModel
    {
        private readonly ThongBaoService _thongBaoService;
        private readonly UserManager<IdentityUser> _userManager;

        public ThongBaoModel(
            ThongBaoService thongBaoService,
            UserManager<IdentityUser> userManager)
        {
            _thongBaoService = thongBaoService;
            _userManager = userManager;
        }

        public List<ThongBao> Notifications { get; set; } = new();
        public int UnreadCount { get; set; }
        public string CurrentFilter { get; set; } = "All";

        public async Task<IActionResult> OnGetAsync(string? filter)
        {
            CurrentFilter = filter ?? "All";

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            var all = await _thongBaoService.GetUserNotificationsAsync(user.Id);

            UnreadCount = all.Count(t => !t.DaDoc);

            Notifications = CurrentFilter switch
            {
                "Unread" => all.Where(t => !t.DaDoc).ToList(),
                "Order" => all.Where(t => t.Loai == "order_update").ToList(),
                "Return" => all.Where(t => t.Loai == "return").ToList(),
                _ => all
            };

            return Page();
        }

        public async Task<IActionResult> OnPostMarkReadAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            await _thongBaoService.MarkAsReadAsync(id, user.Id);

            // Redirect đến link của thông báo (nếu có)
            var tb = await _thongBaoService.GetUserNotificationsAsync(user.Id);
            var clicked = tb.FirstOrDefault(t => t.Id == id);
            if (clicked != null && !string.IsNullOrEmpty(clicked.Link))
            {
                return Redirect(clicked.Link);
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostMarkAllReadAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            await _thongBaoService.MarkAllAsReadAsync(user.Id);
            TempData["Message"] = "Đã đánh dấu tất cả thông báo là đã đọc";
            return RedirectToPage(new { filter = CurrentFilter });
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            await _thongBaoService.DeleteAsync(id, user.Id);
            return RedirectToPage(new { filter = CurrentFilter });
        }

        public string GetTimeAgo(DateTime dt)
        {
            var span = DateTime.Now - dt;
            if (span.TotalMinutes < 1) return "Vừa xong";
            if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} phút trước";
            if (span.TotalHours < 24) return $"{(int)span.TotalHours} giờ trước";
            if (span.TotalDays < 7) return $"{(int)span.TotalDays} ngày trước";
            return dt.ToString("dd/MM/yyyy HH:mm");
        }
    }
}