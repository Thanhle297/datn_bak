using FashionShop.Data;
using FashionShop.Models;
using FashionShop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace FashionShop.Pages.DatHang
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly FashionShopContext _context;
        private readonly GioHangService _cartService;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IConfiguration _config;
        private readonly ShippingService _shippingService;
        public IndexModel(
            FashionShopContext context,
            GioHangService cartService,
            UserManager<IdentityUser> userManager,
            IConfiguration config,
            ShippingService shippingService)
        {
            _context = context;
            _cartService = cartService;
            _userManager = userManager;
            _config = config;
            _shippingService = shippingService;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public List<GioHangItem> Items { get; set; } = new();
        public List<Models.MaGiamGia> AvailableDiscounts { get; set; } = new();

        public decimal TamTinh { get; set; }
        public decimal PhiShip { get; set; }
        public decimal GiamGia { get; set; }
        public decimal TongCong { get; set; }
        public bool IsBuyNow { get; set; }

        // Bank info từ appsettings.json
        public string BankCode { get; set; } = "";
        public string AccountNumber { get; set; } = "";
        public string AccountName { get; set; } = "";
        public string BankName { get; set; } = "";
        public string? StockErrorMessage { get; set; }
        // ✨ Thông tin khu vực ship
        public string ShippingAreaName { get; set; } = "Chưa chọn địa chỉ";
        public string ShippingAreaType { get; set; } = "unknown";
        public class InputModel
        {
            [Required(ErrorMessage = "Vui lòng nhập họ tên")]
            public string HoTen { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
            [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
            public string SoDienThoai { get; set; } = string.Empty;

            [EmailAddress(ErrorMessage = "Email không hợp lệ")]
            public string? Email { get; set; }

            [Required(ErrorMessage = "Vui lòng nhập địa chỉ")]
            public string DiaChi { get; set; } = string.Empty;

            public string? GhiChu { get; set; }

            public string PhuongThucThanhToan { get; set; } = "COD";

            public string? MaGiamGia { get; set; }
             public string? TinhThanh { get; set; }
            public string? TinhThanhCode { get; set; }
             public string? QuanHuyen { get; set; }
             public string? QuanHuyenCode { get; set; }
             public string? PhuongXa { get; set; }
             public string? PhuongXaCode { get; set; }
             public string? DiaChiCuThe { get; set; }
         }

        public async Task<IActionResult> OnGetAsync()
        {
            LoadBankInfo();
            LoadItems();
            await LoadDiscountsAsync();

            if (!Items.Any())
            {
                return Page();
            }

            CalculateTotals();
            await PrefillUserInfoAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            LoadBankInfo();
            LoadItems();
            await LoadDiscountsAsync();

            if (!Items.Any())
            {
                return RedirectToPage("/GioHang/Index");
            }

            CalculateTotals();

            if (!ModelState.IsValid)
            {
                return Page();
            }

            // ═══ KIỂM TRA TỒN KHO ═══
            var stockErrors = new List<string>();
            foreach (var item in Items)
            {
                var bienThe = await _context.BienTheSanPhams
                    .FirstOrDefaultAsync(b => b.SanPhamId == item.SanPhamId && b.Size == item.Size);

                if (bienThe == null || bienThe.SoLuongTon <= 0)
                {
                    stockErrors.Add($"\"{item.TenSanPham}\" (size {item.Size}) đã HẾT HÀNG");
                }
                else if (bienThe.SoLuongTon < item.SoLuong)
                {
                    stockErrors.Add($"\"{item.TenSanPham}\" (size {item.Size}) chỉ còn {bienThe.SoLuongTon} sản phẩm — bạn đang đặt {item.SoLuong}");
                }
            }

            if (stockErrors.Any())
            {
                StockErrorMessage = string.Join(" • ", stockErrors);
                return Page();
            }

            // Áp dụng mã giảm giá (nếu có)
            Models.MaGiamGia? appliedDiscount = null;
            if (!string.IsNullOrWhiteSpace(Input.MaGiamGia))
            {
                appliedDiscount = await _context.MaGiamGias
                    .FirstOrDefaultAsync(m =>
                        m.Code == Input.MaGiamGia &&
                        m.IsActive &&
                        m.NgayBatDau <= DateTime.Now &&
                        m.NgayKetThuc >= DateTime.Now &&
                        m.DaSuDung < m.SoLuong);

                if (appliedDiscount != null && TamTinh >= appliedDiscount.DonHangToiThieu)
                {
                    GiamGia = (TamTinh * appliedDiscount.PhanTramGiam) / 100;
                    if (appliedDiscount.SoTienGiamToiDa > 0 && GiamGia > appliedDiscount.SoTienGiamToiDa)
                    {
                        GiamGia = appliedDiscount.SoTienGiamToiDa ?? 0;
                    }
                }
            }

            // Tính lại tổng tiền cuối cùng
            TongCong = TamTinh + PhiShip - GiamGia;

            // === TẠO ĐƠN HÀNG ===
            var user = await _userManager.GetUserAsync(User);
            var donHang = new Models.DonHang
            {
                HoTen = Input.HoTen,
                SoDienThoai = Input.SoDienThoai,
                Email = Input.Email ?? "",
                DiaChi = Input.DiaChi,
                GhiChu = Input.GhiChu,
                NgayDat = DateTime.Now,
                TrangThai = "Chờ xác nhận",
                PhuongThucThanhToan = Input.PhuongThucThanhToan == "ChuyenKhoan"
                    ? "Chuyển khoản"
                    : "COD",
                TongTien = TongCong,
                UserId = user?.Id,

                // ✨ THÊM MỚI: Lưu địa chỉ chi tiết
                TinhThanh = Input.TinhThanh,
                TinhThanhCode = Input.TinhThanhCode,
                QuanHuyen = Input.QuanHuyen,
                QuanHuyenCode = Input.QuanHuyenCode,
                PhuongXa = Input.PhuongXa,
                PhuongXaCode = Input.PhuongXaCode,
                DiaChiCuThe = Input.DiaChiCuThe
            };

            _context.DonHangs.Add(donHang);
            await _context.SaveChangesAsync();

            // === TẠO CHI TIẾT ĐƠN HÀNG + TRỪ KHO ===
            foreach (var item in Items)
            {
                _context.ChiTietDonHangs.Add(new Models.ChiTietDonHang
                {
                    DonHangId = donHang.Id,
                    SanPhamId = item.SanPhamId,
                    SoLuong = item.SoLuong,
                    DonGia = item.DonGia,
                    ThanhTien = item.ThanhTien
                });

                // Trừ kho biến thể (size)
                var bienThe = await _context.BienTheSanPhams
                    .FirstOrDefaultAsync(b => b.SanPhamId == item.SanPhamId && b.Size == item.Size);
                if (bienThe != null)
                {
                    bienThe.SoLuongTon = Math.Max(0, bienThe.SoLuongTon - item.SoLuong);
                }

                // Trừ kho tổng của sản phẩm
                var sp = await _context.SanPhams.FirstOrDefaultAsync(s => s.Id == item.SanPhamId);
                if (sp != null)
                {
                    sp.SoLuongTon = Math.Max(0, sp.SoLuongTon - item.SoLuong);
                }
            }

            // Cập nhật số lần dùng mã giảm giá
            if (appliedDiscount != null && GiamGia > 0)
            {
                appliedDiscount.DaSuDung++;
            }

            await _context.SaveChangesAsync();

            // Xóa giỏ hàng hoặc BuyNow
            if (IsBuyNow)
            {
                _cartService.ClearBuyNowItem();
            }
            else
            {
                _cartService.ClearCart();
            }

            return RedirectToPage("/DatHang/ThanhCong", new { id = donHang.Id });
        }

        // ═══════════════════════════════════════════
        // HELPERS
        // ═══════════════════════════════════════════

        private void LoadBankInfo()
        {
            BankCode = _config["BankInfo:BankCode"] ?? "mbbank";
            AccountNumber = _config["BankInfo:AccountNumber"] ?? "";
            AccountName = _config["BankInfo:AccountName"] ?? "";
            BankName = _config["BankInfo:BankName"] ?? "MB Bank";
        }

        private void LoadItems()
        {
            // Ưu tiên BuyNow (mua ngay) trước
            var buyNowItem = _cartService.GetBuyNowItem();
            if (buyNowItem != null)
            {
                Items = new List<GioHangItem> { buyNowItem };
                IsBuyNow = true;
            }
            else
            {
                Items = _cartService.GetCart();
                IsBuyNow = false;
            }
        }

        private async Task LoadDiscountsAsync()
        {
            AvailableDiscounts = await _context.MaGiamGias
                .Where(m => m.IsActive
                    && m.NgayBatDau <= DateTime.Now
                    && m.NgayKetThuc >= DateTime.Now
                    && m.DaSuDung < m.SoLuong)
                .OrderByDescending(m => m.PhanTramGiam)
                .ToListAsync();
        }

        private void CalculateTotals()
        {
            TamTinh = Items.Sum(i => i.ThanhTien);

            // ✨ Tính phí ship theo khu vực
            var shipResult = _shippingService.CalculateShipping(
                Input?.TinhThanh,
                Input?.QuanHuyen
            );
            PhiShip = shipResult.Fee;
            ShippingAreaName = shipResult.AreaName;
            ShippingAreaType = shipResult.AreaType;

            TongCong = TamTinh + PhiShip - GiamGia;
        }

        private async Task PrefillUserInfoAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                Input.Email = user.Email;
                Input.SoDienThoai = user.PhoneNumber ?? "";
            }
        }
        // ═══════════════════════════════════════════
        // ✨ AJAX: Tính phí ship realtime khi user chọn địa chỉ
        // ═══════════════════════════════════════════
        public IActionResult OnGetCalculateShipping(string? tinhName, string? huyenName)
        {
            var result = _shippingService.CalculateShipping(tinhName, huyenName);
            return new JsonResult(new
            {
                fee = result.Fee,
                areaName = result.AreaName,
                areaType = result.AreaType,
                feeFormatted = result.Fee == 0
                    ? (result.AreaType == "unknown" ? "—" : "🎉 Miễn phí")
                    : result.Fee.ToString("N0") + "₫"
            });
        }
    }
}