using FashionShop.Data;
using FashionShop.Models;
using FashionShop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.TaiKhoan
{
    [Authorize]
    public class DonHangModel : PageModel
    {
        private readonly FashionShopContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly GioHangService _cartService;

        public DonHangModel(
            FashionShopContext context,
            UserManager<IdentityUser> userManager,
            GioHangService cartService)
        {
            _context = context;
            _userManager = userManager;
            _cartService = cartService;
        }

        public List<Models.DonHang> Orders { get; set; } = new();
        public Dictionary<string, int> StatusCounts { get; set; } = new();
        public string CurrentFilter { get; set; } = "All";
        public HashSet<int> OrdersWithReturnRequest { get; set; } = new();
        public Dictionary<int, HashSet<int>> ReviewedProductsByOrder { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(string? filter)
        {
            CurrentFilter = filter ?? "All";

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            // Lấy tất cả đơn hàng của user
            var allOrders = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.SanPham)
                .Where(d => d.UserId == user.Id)
                .OrderByDescending(d => d.NgayDat)
                .ToListAsync();

            // Đếm số lượng theo trạng thái (cho tabs)
            StatusCounts["All"] = allOrders.Count;
            StatusCounts["Chờ xác nhận"] = allOrders.Count(o => o.TrangThai == "Chờ xác nhận");
            StatusCounts["Đã xác nhận"] = allOrders.Count(o => o.TrangThai == "Đã xác nhận");
            StatusCounts["Đang giao"] = allOrders.Count(o => o.TrangThai == "Đang giao");
            StatusCounts["Đã giao"] = allOrders.Count(o => o.TrangThai == "Đã giao");
            StatusCounts["Hoàn thành"] = allOrders.Count(o => o.TrangThai == "Hoàn thành");
            StatusCounts["Hủy"] = allOrders.Count(o => o.TrangThai == "Hủy");

            // Load list các đơn đã có yêu cầu hoàn (để check hiển thị nút Hoàn đơn)
            var returnRequestOrderIds = await _context.YeuCauHoanDons
                .Where(y => y.UserId == user.Id)
                .Select(y => y.DonHangId)
                .ToListAsync();
            OrdersWithReturnRequest = new HashSet<int>(returnRequestOrderIds);
            // Load các sản phẩm đã đánh giá theo từng đơn hàng
            var allReviews = await _context.DanhGias
                .Where(d => d.UserId == user.Id && d.DonHangId.HasValue)
                .Select(d => new { d.DonHangId, d.SanPhamId })
                .ToListAsync();

            foreach (var rv in allReviews)
            {
                if (!ReviewedProductsByOrder.ContainsKey(rv.DonHangId!.Value))
                    ReviewedProductsByOrder[rv.DonHangId.Value] = new HashSet<int>();
                ReviewedProductsByOrder[rv.DonHangId.Value].Add(rv.SanPhamId);
            }

            // Filter
            Orders = CurrentFilter == "All"
                ? allOrders
                : allOrders.Where(o => o.TrangThai == CurrentFilter).ToList();

            return Page();
        }

        public async Task<IActionResult> OnPostCancelAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            var donHang = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                .FirstOrDefaultAsync(d => d.Id == id && d.UserId == user.Id);

            // Chỉ cho hủy khi đơn còn ở trạng thái "Chờ xác nhận"
            if (donHang != null && donHang.TrangThai == "Chờ xác nhận")
            {
                donHang.TrangThai = "Hủy";

                // Hoàn lại tồn kho cho sản phẩm
                foreach (var ct in donHang.ChiTietDonHangs)
                {
                    var sp = await _context.SanPhams.FirstOrDefaultAsync(s => s.Id == ct.SanPhamId);
                    if (sp != null) sp.SoLuongTon += ct.SoLuong;
                }

                await _context.SaveChangesAsync();
                TempData["Message"] = "Đã hủy đơn hàng thành công";
            }

            return RedirectToPage();
        }

        // ═══════════════════════════════════════════
        // MUA LẠI - Thêm tất cả sản phẩm từ đơn cũ vào giỏ
        // ═══════════════════════════════════════════
        // ═══════════════════════════════════════════
        // MUA LẠI - Thêm tất cả sản phẩm từ đơn cũ vào giỏ
        // ═══════════════════════════════════════════
        public async Task<IActionResult> OnPostMuaLaiAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            var order = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(c => c.SanPham)
                .FirstOrDefaultAsync(d => d.Id == id && d.UserId == user.Id);

            if (order == null)
            {
                TempData["Message"] = "Không tìm thấy đơn hàng";
                return RedirectToPage();
            }

            int addedCount = 0;
            int skippedCount = 0;

            foreach (var ct in order.ChiTietDonHangs)
            {
                // Bỏ qua nếu sản phẩm đã ngừng bán
                if (ct.SanPham == null || !ct.SanPham.IsActive)
                {
                    skippedCount++;
                    continue;
                }

                // Bỏ qua nếu hết hàng
                if (ct.SanPham.SoLuongTon < ct.SoLuong)
                {
                    skippedCount++;
                    continue;
                }

                // Tạo GioHangItem từ ChiTietDonHang
                var cartItem = new Models.GioHangItem
                {
                    SanPhamId = ct.SanPhamId,
                    TenSanPham = ct.SanPham.TenSanPham,
                    HinhAnh = ct.SanPham.HinhAnh,
                    Size = ct.SanPham.Size ?? "M",
                    DonGia = ct.DonGia,
                    SoLuong = ct.SoLuong
                };

                _cartService.AddToCart(cartItem);
                addedCount++;
            }

            if (addedCount > 0)
            {
                var msg = $"Đã thêm {addedCount} sản phẩm vào giỏ hàng";
                if (skippedCount > 0)
                    msg += $". {skippedCount} sản phẩm không thể thêm (hết hàng hoặc ngừng bán)";
                TempData["Message"] = msg;
                return RedirectToPage("/GioHang");
            }

            TempData["Message"] = "Không thể thêm sản phẩm nào vào giỏ. Tất cả đã hết hàng hoặc ngừng bán.";
            return RedirectToPage();
        }
        // ═══════════════════════════════════════════
        // ĐÁNH GIÁ SẢN PHẨM TRỰC TIẾP TỪ TRANG ĐƠN HÀNG
        // ═══════════════════════════════════════════
        public async Task<IActionResult> OnPostDanhGiaAsync(
            int sanPhamId,
            int donHangId,
            int soSao,
            string? binhLuan,
            List<IFormFile>? hinhAnh)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/TaiKhoan/DangNhap");

            // Validate sao
            if (soSao < 1 || soSao > 5)
            {
                TempData["Message"] = "Vui lòng chọn số sao từ 1-5";
                return RedirectToPage();
            }

            // Verify đơn thuộc về user và ở trạng thái Hoàn thành
            var order = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                .FirstOrDefaultAsync(d => d.Id == donHangId && d.UserId == user.Id);

            if (order == null || order.TrangThai != "Hoàn thành")
            {
                TempData["Message"] = "Không thể đánh giá đơn hàng này";
                return RedirectToPage();
            }

            // Check sản phẩm có trong đơn không
            if (!order.ChiTietDonHangs.Any(c => c.SanPhamId == sanPhamId))
            {
                TempData["Message"] = "Sản phẩm không có trong đơn hàng";
                return RedirectToPage();
            }

            // Check đã đánh giá chưa
            var existed = await _context.DanhGias
                .AnyAsync(d => d.SanPhamId == sanPhamId && d.UserId == user.Id && d.DonHangId == donHangId);
            if (existed)
            {
                TempData["Message"] = "Bạn đã đánh giá sản phẩm này rồi";
                return RedirectToPage();
            }

            // Upload ảnh
            var imageUrls = new List<string>();
            if (hinhAnh != null && hinhAnh.Any())
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "danhgia");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                foreach (var file in hinhAnh.Where(f => f != null && f.Length > 0).Take(5))
                {
                    if (file.Length > 5 * 1024 * 1024) continue;
                    var ext = Path.GetExtension(file.FileName).ToLower();
                    if (!new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" }.Contains(ext)) continue;

                    var fileName = $"dg_{DateTime.Now.Ticks}_{Guid.NewGuid():N}{ext}";
                    var filePath = Path.Combine(uploadsFolder, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }
                    imageUrls.Add($"/images/danhgia/{fileName}");
                }
            }

            // Tạo đánh giá
            var danhGia = new DanhGia
            {
                SanPhamId = sanPhamId,
                DonHangId = donHangId,
                UserId = user.Id,
                HoTen = order.HoTen,
                SoSao = soSao,
                BinhLuan = binhLuan,
                HinhAnh = imageUrls.Any() ? string.Join(";", imageUrls) : null,
                NgayTao = DateTime.Now
            };
            _context.DanhGias.Add(danhGia);
            await _context.SaveChangesAsync();

            TempData["Message"] = "✓ Cảm ơn bạn đã đánh giá!";
            return RedirectToPage();
        }
    }
}