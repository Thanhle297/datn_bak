using FashionShop.Data;
using FashionShop.Models;
using FashionShop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.GioHang
{
    [Authorize] // Bắt buộc phải đăng nhập mới vào được
    public class IndexModel : PageModel
    {
        // Map tồn kho theo key: "SanPhamId-Size"
        public Dictionary<string, int> StockMap { get; set; } = new();

        // Kiểm tra có sản phẩm hết hàng / thiếu hàng không
        public bool HasStockIssue { get; set; }

        private readonly GioHangService _cartService;
        private readonly ApplicationDbContext _context;

        public IndexModel(
            GioHangService cartService,
            ApplicationDbContext context)
        {
            _cartService = cartService;
            _context = context;
        }

        public List<GioHangItem> Items { get; set; } = new();
        public decimal TongTien { get; set; }

        // Load trang giỏ hàng
        public async Task<IActionResult> OnGetAsync()
        {
            LoadCart();

            // Kiểm tra tồn kho cho từng item trong giỏ
            foreach (var item in Items)
            {
                var stock = await _context.BienTheSanPhams
                    .Where(b => b.SanPhamId == item.SanPhamId
                             && b.Size == item.Size)
                    .Select(b => (int?)b.SoLuongTon)
                    .FirstOrDefaultAsync() ?? 0;

                // Lưu tồn kho vào dictionary
                StockMap[$"{item.SanPhamId}-{item.Size}"] = stock;

                // Nếu hết hàng hoặc số lượng vượt tồn kho
                if (stock == 0 || stock < item.SoLuong)
                {
                    HasStockIssue = true;
                }
            }

            return Page();
        }

        // Cập nhật số lượng
        public IActionResult OnPostUpdateQty(
            int sanPhamId,
            string size,
            int soLuong)
        {
            _cartService.UpdateQuantity(
                sanPhamId,
                size,
                soLuong);

            return RedirectToPage();
        }

        // Xóa 1 sản phẩm khỏi giỏ
        public IActionResult OnPostRemove(
            int sanPhamId,
            string size)
        {
            _cartService.RemoveFromCart(
                sanPhamId,
                size);

            TempData["Success"] =
                "Đã xóa sản phẩm khỏi giỏ hàng.";

            return RedirectToPage();
        }

        // Xóa toàn bộ giỏ hàng
        public IActionResult OnPostClear()
        {
            _cartService.ClearCart();

            TempData["Success"] =
                "Đã xóa toàn bộ giỏ hàng.";

            return RedirectToPage();
        }

        // Load dữ liệu giỏ hàng
        private void LoadCart()
        {
            Items = _cartService.GetCart();
            TongTien = _cartService.GetTotalPrice();
        }
    }
}