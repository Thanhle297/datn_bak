using FashionShop.Data;
using FashionShop.Models;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Services
{
    public class ThongBaoService
    {
        private readonly FashionShopContext _context;

        public ThongBaoService(FashionShopContext context)
        {
            _context = context;
        }

        // ═══════════════════════════════════════════
        // TẠO THÔNG BÁO
        // ═══════════════════════════════════════════

        public async Task<ThongBao> CreateAsync(
            string userId,
            string tieuDe,
            string? noiDung = null,
            string? link = null,
            string loai = "order_update",
            string? icon = null,
            string? color = null,
            int? donHangId = null)
        {
            var tb = new ThongBao
            {
                UserId = userId,
                TieuDe = tieuDe,
                NoiDung = noiDung,
                Link = link,
                Loai = loai,
                Icon = icon ?? "fa-bell",
                Color = color ?? "#ff4d00",
                DonHangId = donHangId,
                DaDoc = false,
                NgayTao = DateTime.Now
            };

            _context.ThongBaos.Add(tb);
            await _context.SaveChangesAsync();
            return tb;
        }

        // ═══════════════════════════════════════════
        // HELPER: TẠO THÔNG BÁO KHI TRẠNG THÁI ĐƠN ĐỔI
        // ═══════════════════════════════════════════

        public async Task CreateOrderStatusNotificationAsync(DonHang donHang, string newStatus, string? lyDo = null)
        {
            if (string.IsNullOrEmpty(donHang.UserId)) return;

            string tieuDe = "";
            string? noiDung = lyDo;
            string icon = "fa-bell";
            string color = "#ff4d00";

            switch (newStatus)
            {
                case TrangThaiService.TrangThaiDonHang.DaXacNhan:
                    tieuDe = $"Đơn hàng #FS{donHang.Id:D6} đã được xác nhận";
                    noiDung = "Shop đang chuẩn bị đơn hàng của bạn";
                    icon = "fa-circle-check";
                    color = "#1565c0";
                    break;

                case TrangThaiService.TrangThaiDonHang.DangGiao:
                    tieuDe = $"Đơn hàng #FS{donHang.Id:D6} đang được giao";
                    noiDung = "Shipper sẽ liên hệ với bạn sớm";
                    icon = "fa-truck-fast";
                    color = "#6a1b9a";
                    break;

                case TrangThaiService.TrangThaiDonHang.DaGiao:
                    tieuDe = $"Đơn hàng #FS{donHang.Id:D6} đã giao thành công";
                    noiDung = "Cảm ơn bạn đã mua hàng! Hãy đánh giá sản phẩm để được hỗ trợ tốt hơn.";
                    icon = "fa-box-archive";
                    color = "#2e7d32";
                    break;

                case TrangThaiService.TrangThaiDonHang.GiaoThatBai:
                    tieuDe = $"Đơn hàng #FS{donHang.Id:D6} giao không thành công";
                    noiDung = lyDo ?? "Shop sẽ liên hệ để giao lại trong thời gian sớm nhất";
                    icon = "fa-triangle-exclamation";
                    color = "#d63b1a";
                    break;

                case TrangThaiService.TrangThaiDonHang.Huy:
                    tieuDe = $"Đơn hàng #FS{donHang.Id:D6} đã bị hủy";
                    noiDung = lyDo ?? "Đơn hàng đã được hủy. Liên hệ shop nếu có thắc mắc.";
                    icon = "fa-circle-xmark";
                    color = "#c62828";
                    break;

                case TrangThaiService.TrangThaiDonHang.HoanThanh:
                    tieuDe = $"Đơn hàng #FS{donHang.Id:D6} đã hoàn thành";
                    noiDung = "Cảm ơn bạn đã mua hàng! Hãy đánh giá sản phẩm để giúp shop tốt hơn.";
                    icon = "fa-circle-check";
                    color = "#1b5e20";
                    break;

                case TrangThaiService.TrangThaiDonHang.KhieuNai:
                    tieuDe = $"Khiếu nại đơn #FS{donHang.Id:D6} đang chờ xử lý";
                    noiDung = "Shop đã tiếp nhận khiếu nại của bạn. Sẽ phản hồi trong 1-2 ngày làm việc.";
                    icon = "fa-circle-exclamation";
                    color = "#d84315";
                    break;
            }

            if (!string.IsNullOrEmpty(tieuDe))
            {
                await CreateAsync(
                    userId: donHang.UserId,
                    tieuDe: tieuDe,
                    noiDung: noiDung,
                    link: $"/DatHang/ThanhCong/{donHang.Id}",
                    loai: "order_update",
                    icon: icon,
                    color: color,
                    donHangId: donHang.Id
                );
            }
        }

        // ═══════════════════════════════════════════
        // LẤY DANH SÁCH + ĐẾM CHƯA ĐỌC
        // ═══════════════════════════════════════════

        public async Task<List<ThongBao>> GetUserNotificationsAsync(string userId, int take = 50)
        {
            return await _context.ThongBaos
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.NgayTao)
                .Take(take)
                .ToListAsync();
        }

        public async Task<int> GetUnreadCountAsync(string userId)
        {
            return await _context.ThongBaos
                .CountAsync(t => t.UserId == userId && !t.DaDoc);
        }

        public async Task<List<ThongBao>> GetRecentForDropdownAsync(string userId, int take = 5)
        {
            return await _context.ThongBaos
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.NgayTao)
                .Take(take)
                .ToListAsync();
        }

        // ═══════════════════════════════════════════
        // ĐÁNH DẤU ĐÃ ĐỌC
        // ═══════════════════════════════════════════

        public async Task MarkAsReadAsync(int notificationId, string userId)
        {
            var tb = await _context.ThongBaos
                .FirstOrDefaultAsync(t => t.Id == notificationId && t.UserId == userId);
            if (tb != null && !tb.DaDoc)
            {
                tb.DaDoc = true;
                await _context.SaveChangesAsync();
            }
        }

        public async Task MarkAllAsReadAsync(string userId)
        {
            var unread = await _context.ThongBaos
                .Where(t => t.UserId == userId && !t.DaDoc)
                .ToListAsync();
            foreach (var tb in unread)
            {
                tb.DaDoc = true;
            }
            await _context.SaveChangesAsync();
        }

        // ═══════════════════════════════════════════
        // XÓA THÔNG BÁO
        // ═══════════════════════════════════════════

        public async Task DeleteAsync(int notificationId, string userId)
        {
            var tb = await _context.ThongBaos
                .FirstOrDefaultAsync(t => t.Id == notificationId && t.UserId == userId);
            if (tb != null)
            {
                _context.ThongBaos.Remove(tb);
                await _context.SaveChangesAsync();
            }
        }
    }
}