using FashionShop.Data;
using FashionShop.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ═══════════════════════════════════════════════════════
// KESTREL — Tăng giới hạn header để tránh lỗi 400 do cookie lớn
// ═══════════════════════════════════════════════════════
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestHeadersTotalSize = 65536; // 64KB
    options.Limits.MaxRequestHeaderCount = 200;
});

// ═══════════════════════════════════════════════════════
// DATABASE CONTEXT
// ═══════════════════════════════════════════════════════
builder.Services.AddDbContext<FashionShopContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ═══════════════════════════════════════════════════════
// IDENTITY + ROLE
// ═══════════════════════════════════════════════════════
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireDigit = false;
    options.User.RequireUniqueEmail = true;
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

// ═══════════════════════════════════════════════════════
// RAZOR PAGES + AUTHORIZATION
// ═══════════════════════════════════════════════════════
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
    options.Conventions.AllowAnonymousToPage("/Admin/DangNhap");
    options.Conventions.AllowAnonymousToPage("/Admin/DangXuat");
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
});

// ═══════════════════════════════════════════════════════
// COOKIE CONFIG (Admin / Khách riêng biệt + SameSite chống lỗi 400)
// ═══════════════════════════════════════════════════════
builder.Services.ConfigureApplicationCookie(options =>
{
    // Cookie settings
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);

    // Redirect khi chưa login
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/Admin"))
            context.Response.Redirect("/Admin/DangNhap");
        else
            context.Response.Redirect("/TaiKhoan/DangNhap");
        return Task.CompletedTask;
    };

    // Redirect khi không có quyền truy cập
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/Admin"))
            context.Response.Redirect("/Admin/DangNhap?accessDenied=1");
        else
            context.Response.Redirect("/TaiKhoan/DangNhap");
        return Task.CompletedTask;
    };
});

// ═══════════════════════════════════════════════════════
// SESSION + GIỎ HÀNG SERVICE
// ═══════════════════════════════════════════════════════
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromDays(7);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<FashionShop.Services.GioHangService>();
builder.Services.AddScoped<FashionShop.Services.TrangThaiService>();
builder.Services.AddScoped<FashionShop.Services.ThongBaoService>();
builder.Services.AddSingleton<ShippingService>();

// ═══════════════════════════════════════════════════════
// BUILD APP
// ═══════════════════════════════════════════════════════
var app = builder.Build();

// ═══════════════════════════════════════════════════════
// XỬ LÝ LỖI 400 — tự xoá cookies hỏng và redirect về trang chủ
// ═══════════════════════════════════════════════════════
app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;
    var request = context.HttpContext.Request;

    if (response.StatusCode == 400 && !request.Path.StartsWithSegments("/api"))
    {
        // Xoá hết cookies bị hỏng
        foreach (var cookieName in request.Cookies.Keys)
        {
            response.Cookies.Delete(cookieName);
        }
        response.Redirect("/?expired=1");
    }

    await Task.CompletedTask;
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Thứ tự middleware quan trọng: Session → Authentication → Authorization
app.UseSession();
app.UseAuthentication();
app.UseMiddleware<FashionShop.Middleware.CheckLockedMiddleware>();
app.UseAuthorization();

// ═══════════════════════════════════════════════════════
// SEED ADMIN ACCOUNT
// ═══════════════════════════════════════════════════════
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

    // Tạo role Admin nếu chưa có
    if (!await roleManager.RoleExistsAsync("Admin"))
    {
        await roleManager.CreateAsync(new IdentityRole("Admin"));
    }

    // Tạo tài khoản Admin mặc định
    string adminEmail = "admin@fashionshop.com";
    string adminPassword = "Admin@123";

    var adminUser = await userManager.FindByEmailAsync(adminEmail);
    if (adminUser == null)
    {
        adminUser = new IdentityUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true,
            PhoneNumber = "0123456789"
        };

        var result = await userManager.CreateAsync(adminUser, adminPassword);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }
    }
    else
    {
        if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }
    }
}

app.MapRazorPages();

app.Run();
