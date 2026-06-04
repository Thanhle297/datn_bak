using Microsoft.AspNetCore.Identity;

namespace FashionShop.Middleware
{
    public class CheckLockedMiddleware
    {
        private readonly RequestDelegate _next;

        public CheckLockedMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(
            HttpContext context,
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager)
        {
            // Chỉ kiểm tra khi user đang đăng nhập
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var user = await userManager.GetUserAsync(context.User);

                if (user != null)
                {
                    // Kiểm tra trạng thái khoá
                    bool isLocked = user.LockoutEnd.HasValue
                                    && user.LockoutEnd > DateTimeOffset.Now;

                    if (isLocked)
                    {
                        // Đăng xuất ngay lập tức
                        await signInManager.SignOutAsync();

                        // Redirect về trang đăng nhập với thông báo
                        context.Response.Redirect("/TaiKhoan/DangNhap?locked=1");
                        return;
                    }
                }
            }

            await _next(context);
        }
    }
}