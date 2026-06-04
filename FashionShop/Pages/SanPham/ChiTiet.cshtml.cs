using FashionShop.Data;
using FashionShop.Models;
using FashionShop.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.SanPham
{
    public class ChiTietModel : PageModel
    {
        private readonly FashionShopContext _context;
        private readonly GioHangService _cartService;
        private readonly UserManager<IdentityUser> _userManager;

        public ChiTietModel(
            FashionShopContext context,
            GioHangService cartService,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _cartService = cartService;
            _userManager = userManager;
        }

        // ✨ Filter sao từ query string (?FilterStars=5)
        [BindProperty(SupportsGet = true)]
        public int? FilterStars { get; set; }

        public int? CurrentOrderId { get; set; }
        public Models.SanPham SanPham { get; set; } = new();
        public List<Models.SanPham> SanPhamLienQuan { get; set; } = new();

        // === ĐÁNH GIÁ ===
        public List<Models.DanhGia> Reviews { get; set; } = new();
        public double AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public Dictionary<int, int> StarBreakdown { get; set; } = new();
        public bool CanReview { get; set; }
        public bool HasReviewed { get; set; }

        public async Task<IActionResult> OnGetAsync(int id, int? orderId)
        {
            var sp = await _context.SanPhams
                .Include(s => s.DanhMuc)
                .Include(s => s.BienThes)
                .FirstOrDefaultAsync(s => s.Id == id && s.IsActive);

            if (sp == null) return RedirectToPage("Index");

            SanPham = sp;

            // Lấy 4 sản phẩm liên quan cùng danh mục
            SanPhamLienQuan = await _context.SanPhams
                .Include(s => s.DanhMuc)
                .Where(s => s.IsActive
                    && s.DanhMucId == sp.DanhMucId
                    && s.Id != id)
                .OrderByDescending(s => s.NgayTao)
                .Take(4)
                .ToListAsync();

            if (SanPhamLienQuan.Count < 4)
            {
                var moreProducts = await _context.SanPhams
                    .Include(s => s.DanhMuc)
                    .Where(s => s.IsActive
                        && s.DanhMucId != sp.DanhMucId
                        && s.Id != id)
                    .OrderByDescending(s => s.NgayTao)
                    .Take(4 - SanPhamLienQuan.Count)
                    .ToListAsync();
                SanPhamLienQuan.AddRange(moreProducts);
            }

            // ═══ LOAD TẤT CẢ ĐÁNH GIÁ ═══
            var allReviews = await _context.DanhGias
                .Where(d => d.SanPhamId == id)
                .OrderByDescending(d => d.NgayTao)
                .ToListAsync();

            // ✨ Tính tổng & breakdown từ TẤT CẢ reviews (không bị ảnh hưởng bởi filter)
            ReviewCount = allReviews.Count;
            AverageRating = ReviewCount > 0
                ? Math.Round(allReviews.Average(r => r.SoSao), 1)
                : 0;

            for (int i = 1; i <= 5; i++)
            {
                StarBreakdown[i] = allReviews.Count(r => r.SoSao == i);
            }

            // ✨ Apply FILTER cho list hiển thị (chỉ filter list, breakdown vẫn full)
            Reviews = FilterStars.HasValue && FilterStars.Value >= 1 && FilterStars.Value <= 5
                ? allReviews.Where(r => r.SoSao == FilterStars.Value).ToList()
                : allReviews;

            // Kiểm tra user có quyền đánh giá
            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    CurrentOrderId = orderId;

                    if (orderId.HasValue)
                    {
                        // === CASE 1: Có context đơn hàng cụ thể ===
                        var order = await _context.DonHangs
                            .Include(d => d.ChiTietDonHangs)
                            .FirstOrDefaultAsync(d => d.Id == orderId.Value
                                && d.UserId == user.Id
                                && d.TrangThai == "Đã giao"
                                && d.ChiTietDonHangs.Any(c => c.SanPhamId == id));

                        if (order != null)
                        {
                            HasReviewed = await _context.DanhGias
                                .AnyAsync(d => d.UserId == user.Id
                                    && d.SanPhamId == id
                                    && d.DonHangId == orderId.Value);

                            CanReview = !HasReviewed;
                        }
                    }
                    else
                    {
                        // === CASE 2: Không có context đơn ===
                        var deliveredOrderIds = await _context.DonHangs
                            .Where(d => d.UserId == user.Id
                                && d.TrangThai == "Đã giao"
                                && d.ChiTietDonHangs.Any(c => c.SanPhamId == id))
                            .Select(d => d.Id)
                            .ToListAsync();

                        var reviewedOrderIds = await _context.DanhGias
                            .Where(d => d.UserId == user.Id
                                && d.SanPhamId == id
                                && d.DonHangId != null)
                            .Select(d => d.DonHangId!.Value)
                            .ToListAsync();

                        var unreviewedOrderIds = deliveredOrderIds.Except(reviewedOrderIds).ToList();

                        CanReview = unreviewedOrderIds.Any();
                        HasReviewed = deliveredOrderIds.Any() && !CanReview;

                        if (CanReview)
                        {
                            CurrentOrderId = unreviewedOrderIds.First();
                        }
                    }
                }
            }

            return Page();
        }

        // ═══ Thêm vào giỏ hàng (AJAX) ═══
        public async Task<IActionResult> OnPostAddToCartAsync(int id, string size, int soLuong)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return new JsonResult(new
                {
                    success = false,
                    redirect = $"/TaiKhoan/DangNhap?returnUrl=/SanPham/ChiTiet/{id}"
                });
            }

            var sp = await _context.SanPhams
                .Include(s => s.BienThes)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sp == null)
            {
                return new JsonResult(new { success = false, message = "Sản phẩm không tồn tại" });
            }

            _cartService.AddToCart(new GioHangItem
            {
                SanPhamId = sp.Id,
                TenSanPham = sp.TenSanPham,
                HinhAnh = sp.HinhAnh,
                Size = size,
                DonGia = sp.GiaKhuyenMai ?? sp.Gia,
                SoLuong = soLuong
            });

            return new JsonResult(new
            {
                success = true,
                message = $"Đã thêm \"{sp.TenSanPham}\" (size {size}) vào giỏ!",
                totalQty = _cartService.GetTotalQuantity()
            });
        }

        // ═══ MUA NGAY ═══
        public async Task<IActionResult> OnPostBuyNowAsync(int id, string size, int soLuong)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToPage("/TaiKhoan/DangNhap", new { returnUrl = $"/SanPham/ChiTiet/{id}" });
            }

            var sp = await _context.SanPhams.FirstOrDefaultAsync(s => s.Id == id);
            if (sp == null) return RedirectToPage("Index");

            _cartService.SetBuyNowItem(new GioHangItem
            {
                SanPhamId = sp.Id,
                TenSanPham = sp.TenSanPham,
                HinhAnh = sp.HinhAnh,
                Size = size,
                DonGia = sp.GiaKhuyenMai ?? sp.Gia,
                SoLuong = soLuong
            });

            return RedirectToPage("/DatHang/Index");
        }

        // ═══ GỬI ĐÁNH GIÁ ═══
        public async Task<IActionResult> OnPostReviewAsync(int id, int soSao, string? binhLuan, List<IFormFile>? hinhAnh, int orderId)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToPage("/TaiKhoan/DangNhap");
            }

            if (soSao < 1 || soSao > 5)
            {
                TempData["ReviewError"] = "Vui lòng chọn số sao từ 1-5";
                return Redirect($"/SanPham/ChiTiet/{id}#reviews");
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            var hasDeliveredOrder = await _context.DonHangs
                .Where(d => d.UserId == user.Id && d.TrangThai == "Đã giao")
                .AnyAsync(d => d.ChiTietDonHangs.Any(c => c.SanPhamId == id));

            if (!hasDeliveredOrder)
            {
                TempData["ReviewError"] = "Bạn cần mua và nhận sản phẩm này mới có thể đánh giá";
                return Redirect($"/SanPham/ChiTiet/{id}#reviews");
            }

            var validOrder = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                .FirstOrDefaultAsync(d => d.Id == orderId
                    && d.UserId == user.Id
                    && d.TrangThai == "Đã giao"
                    && d.ChiTietDonHangs.Any(c => c.SanPhamId == id));

            if (validOrder == null)
            {
                TempData["ReviewError"] = "Đơn hàng không hợp lệ để đánh giá";
                return Redirect($"/SanPham/ChiTiet/{id}#reviews");
            }

            var alreadyReviewed = await _context.DanhGias
                .AnyAsync(d => d.SanPhamId == id
                    && d.UserId == user.Id
                    && d.DonHangId == orderId);
            if (alreadyReviewed)
            {
                TempData["ReviewError"] = "Bạn đã đánh giá sản phẩm này cho đơn hàng này rồi";
                return Redirect($"/SanPham/ChiTiet/{id}#reviews");
            }

            // ═══ UPLOAD ẢNH ═══
            var imageUrls = new List<string>();
            if (hinhAnh != null && hinhAnh.Any())
            {
                var validFiles = hinhAnh.Where(f => f != null && f.Length > 0).Take(5);

                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "reviews");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                foreach (var file in validFiles)
                {
                    if (file.Length > 5 * 1024 * 1024) continue;
                    var ext = Path.GetExtension(file.FileName).ToLower();
                    if (!new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" }.Contains(ext)) continue;

                    var fileName = $"review_{DateTime.Now.Ticks}_{Guid.NewGuid():N}{ext}";
                    var filePath = Path.Combine(uploadsFolder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    imageUrls.Add($"/images/reviews/{fileName}");
                }
            }

            var hoTen = user.Email?.Split('@')[0] ?? "Khách hàng";
            _context.DanhGias.Add(new Models.DanhGia
            {
                SanPhamId = id,
                DonHangId = orderId,
                UserId = user.Id,
                HoTen = hoTen,
                SoSao = soSao,
                BinhLuan = binhLuan,
                HinhAnh = imageUrls.Any() ? string.Join(";", imageUrls) : null,
                NgayTao = DateTime.Now
            });

            await _context.SaveChangesAsync();
            TempData["ReviewSuccess"] = "✓ Cảm ơn bạn đã đánh giá sản phẩm!";

            return Redirect($"/SanPham/ChiTiet/{id}#reviews");
        }
    }
}