using FashionShop.Data;
using FashionShop.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

namespace FashionShop.Services
{
    public class GioHangService
    {
        private const string BUY_NOW_KEY = "BuyNowItem";
        private const string CART_KEY = "GioHang";
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly FashionShopContext _context;

        public GioHangService(
            IHttpContextAccessor httpContextAccessor,
            FashionShopContext context)
        {
            _httpContextAccessor = httpContextAccessor;
            _context = context;
        }

        private string? GetUserId()
        {
            return _httpContextAccessor.HttpContext?.User
                .FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        // ═══ Lấy giỏ hàng ═══
        public List<GioHangItem> GetCart()
        {
            var userId = GetUserId();
            if (!string.IsNullOrEmpty(userId))
            {
                // ĐÃ ĐĂNG NHẬP → lấy từ DB
                return _context.GioHangDBs
                    .Where(g => g.UserId == userId)
                    .OrderByDescending(g => g.NgayThem)
                    .Select(g => new GioHangItem
                    {
                        SanPhamId = g.SanPhamId,
                        TenSanPham = g.TenSanPham,
                        HinhAnh = g.HinhAnh,
                        Size = g.Size,
                        DonGia = g.DonGia,
                        SoLuong = g.SoLuong
                    })
                    .ToList();
            }

            // Chưa đăng nhập → lấy từ Session
            var session = _httpContextAccessor.HttpContext?.Session;
            if (session == null) return new List<GioHangItem>();
            var json = session.GetString(CART_KEY);
            if (string.IsNullOrEmpty(json)) return new List<GioHangItem>();
            return JsonSerializer.Deserialize<List<GioHangItem>>(json) ?? new List<GioHangItem>();
        }

        // ═══ Thêm vào giỏ ═══
        public void AddToCart(GioHangItem item)
        {
            var userId = GetUserId();
            if (!string.IsNullOrEmpty(userId))
            {
                var existing = _context.GioHangDBs.FirstOrDefault(g =>
                    g.UserId == userId && g.SanPhamId == item.SanPhamId && g.Size == item.Size);

                if (existing != null)
                {
                    existing.SoLuong += item.SoLuong;
                }
                else
                {
                    _context.GioHangDBs.Add(new GioHangDB
                    {
                        UserId = userId,
                        SanPhamId = item.SanPhamId,
                        TenSanPham = item.TenSanPham,
                        HinhAnh = item.HinhAnh,
                        Size = item.Size,
                        DonGia = item.DonGia,
                        SoLuong = item.SoLuong,
                        NgayThem = DateTime.Now
                    });
                }
                _context.SaveChanges();
                return;
            }

            // Fallback session (guest)
            var cart = GetCart();
            var ex = cart.FirstOrDefault(x => x.SanPhamId == item.SanPhamId && x.Size == item.Size);
            if (ex != null) ex.SoLuong += item.SoLuong;
            else cart.Add(item);
            SaveCartSession(cart);
        }

        // ═══ Cập nhật số lượng ═══
        public void UpdateQuantity(int sanPhamId, string size, int soLuong)
        {
            var userId = GetUserId();
            if (!string.IsNullOrEmpty(userId))
            {
                var item = _context.GioHangDBs.FirstOrDefault(g =>
                    g.UserId == userId && g.SanPhamId == sanPhamId && g.Size == size);

                if (item != null)
                {
                    if (soLuong <= 0)
                        _context.GioHangDBs.Remove(item);
                    else
                        item.SoLuong = soLuong;

                    _context.SaveChanges();
                }
                return;
            }

            // Session fallback
            var cart = GetCart();
            var i = cart.FirstOrDefault(x => x.SanPhamId == sanPhamId && x.Size == size);
            if (i != null)
            {
                if (soLuong <= 0) cart.Remove(i);
                else i.SoLuong = soLuong;
                SaveCartSession(cart);
            }
        }

        // ═══ Xóa item ═══
        public void RemoveFromCart(int sanPhamId, string size)
        {
            var userId = GetUserId();
            if (!string.IsNullOrEmpty(userId))
            {
                var item = _context.GioHangDBs.FirstOrDefault(g =>
                    g.UserId == userId && g.SanPhamId == sanPhamId && g.Size == size);
                if (item != null)
                {
                    _context.GioHangDBs.Remove(item);
                    _context.SaveChanges();
                }
                return;
            }

            var cart = GetCart();
            cart.RemoveAll(x => x.SanPhamId == sanPhamId && x.Size == size);
            SaveCartSession(cart);
        }

        // ═══ Xóa toàn bộ ═══
        public void ClearCart()
        {
            var userId = GetUserId();
            if (!string.IsNullOrEmpty(userId))
            {
                var items = _context.GioHangDBs.Where(g => g.UserId == userId).ToList();
                _context.GioHangDBs.RemoveRange(items);
                _context.SaveChanges();
                return;
            }
            _httpContextAccessor.HttpContext?.Session.Remove(CART_KEY);
        }

        public int GetTotalQuantity() => GetCart().Sum(x => x.SoLuong);
        public decimal GetTotalPrice() => GetCart().Sum(x => x.ThanhTien);

        // Helper Session
        private void SaveCartSession(List<GioHangItem> cart)
        {
            var session = _httpContextAccessor.HttpContext?.Session;
            if (session == null) return;
            var json = JsonSerializer.Serialize(cart);
            session.SetString(CART_KEY, json);
        }

        // ═══ MUA NGAY (vẫn dùng Session - tạm thời) ═══
        public void SetBuyNowItem(GioHangItem item)
        {
            var session = _httpContextAccessor.HttpContext?.Session;
            if (session == null) return;
            var json = JsonSerializer.Serialize(item);
            session.SetString(BUY_NOW_KEY, json);
        }

        public GioHangItem? GetBuyNowItem()
        {
            var session = _httpContextAccessor.HttpContext?.Session;
            if (session == null) return null;
            var json = session.GetString(BUY_NOW_KEY);
            if (string.IsNullOrEmpty(json)) return null;
            return JsonSerializer.Deserialize<GioHangItem>(json);
        }

        public void ClearBuyNowItem()
        {
            _httpContextAccessor.HttpContext?.Session.Remove(BUY_NOW_KEY);
        }
    }
}