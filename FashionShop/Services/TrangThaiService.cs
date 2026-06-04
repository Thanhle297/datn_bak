using FashionShop.Data;
using FashionShop.Models;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Services
{
    public class TrangThaiService
    {
        private readonly FashionShopContext _context;
        private readonly ThongBaoService _thongBaoService;

        public TrangThaiService(FashionShopContext context, ThongBaoService thongBaoService)
        {
            _context = context;
            _thongBaoService = thongBaoService;
        }

        // ═══════════════════════════════════════════
        // STATE MACHINE — TRẠNG THÁI ĐƠN HÀNG
        // ═══════════════════════════════════════════

        // Danh sách các trạng thái hợp lệ
        public static class TrangThaiDonHang
        {
            public const string ChoXacNhan = "Chờ xác nhận";
            public const string DaXacNhan = "Đã xác nhận";
            public const string DangGiao = "Đang giao";
            public const string DaGiao = "Đã giao";
            public const string GiaoThatBai = "Giao thất bại";
            public const string Huy = "Hủy";
            public const string HoanThanh = "Hoàn thành";      // ← MỚI
            public const string KhieuNai = "Khiếu nại";        // ← MỚI
            public const string YeuCauTraHang = "Yêu cầu trả hàng";
            public const string DaHoanTien = "Đã hoàn tiền";
        }
        // ═══════════════════════════════════════════
        // STATE MACHINE — YÊU CẦU HOÀN ĐƠN
        // ═══════════════════════════════════════════

        public static class TrangThaiHoanDon
        {
            public const string ChoXuLy = "Chờ xử lý";
            public const string DaDuyet = "Đã duyệt";
            public const string DaNhanHang = "Đã nhận hàng";
            public const string DaHoanTien = "Đã hoàn tiền";
            public const string TuChoi = "Từ chối";
        }

        private static readonly Dictionary<string, List<string>> AllowedHoanDonTransitions = new()
        {
            [TrangThaiHoanDon.ChoXuLy] = new List<string>
    {
        TrangThaiHoanDon.DaDuyet,
        TrangThaiHoanDon.TuChoi
    },
            [TrangThaiHoanDon.DaDuyet] = new List<string>
    {
        TrangThaiHoanDon.DaNhanHang,
        TrangThaiHoanDon.TuChoi  // Khách không gửi hàng về
    },
            [TrangThaiHoanDon.DaNhanHang] = new List<string>
    {
        TrangThaiHoanDon.DaHoanTien,
        TrangThaiHoanDon.TuChoi  // Hàng bị hỏng nặng
    },
            [TrangThaiHoanDon.DaHoanTien] = new List<string>(),  // Terminal
            [TrangThaiHoanDon.TuChoi] = new List<string>()       // Terminal
        };

        public List<string> GetAllowedNextHoanDonStates(string current)
        {
            return AllowedHoanDonTransitions.ContainsKey(current)
                ? AllowedHoanDonTransitions[current]
                : new List<string>();
        }

        public static (string icon, string color, string bgColor) GetHoanDonStatusUI(string status)
        {
            return status switch
            {
                TrangThaiHoanDon.ChoXuLy => ("fa-hourglass-half", "#b8761e", "#fff8e1"),
                TrangThaiHoanDon.DaDuyet => ("fa-circle-check", "#1565c0", "#e3f2fd"),
                TrangThaiHoanDon.DaNhanHang => ("fa-box-archive", "#6a1b9a", "#f3e5f5"),
                TrangThaiHoanDon.DaHoanTien => ("fa-money-bill-transfer", "#00695c", "#e0f2f1"),
                TrangThaiHoanDon.TuChoi => ("fa-circle-xmark", "#c62828", "#ffebee"),
                _ => ("fa-circle", "#666", "#f5f5f5")
            };
        }

        // Quy tắc transitions — từ trạng thái nào → được phép sang đâu
        private static readonly Dictionary<string, List<string>> AllowedTransitions = new()
        {
            [TrangThaiDonHang.ChoXacNhan] = new List<string>
    {
        TrangThaiDonHang.DaXacNhan,
        TrangThaiDonHang.Huy
    },
            [TrangThaiDonHang.DaXacNhan] = new List<string>
    {
        TrangThaiDonHang.DangGiao,
        TrangThaiDonHang.Huy
    },
            [TrangThaiDonHang.DangGiao] = new List<string>
    {
        TrangThaiDonHang.DaGiao,
        TrangThaiDonHang.GiaoThatBai
    },
            [TrangThaiDonHang.GiaoThatBai] = new List<string>
    {
        TrangThaiDonHang.DangGiao,
        TrangThaiDonHang.Huy
    },
            [TrangThaiDonHang.DaGiao] = new List<string>
    {
        TrangThaiDonHang.DangGiao,           // Đảo trong 24h
        TrangThaiDonHang.HoanThanh,          // Khách xác nhận / auto
        TrangThaiDonHang.KhieuNai            // Khách báo chưa nhận
    },
            [TrangThaiDonHang.KhieuNai] = new List<string>
    {
        TrangThaiDonHang.HoanThanh,          // Admin giải quyết OK
        TrangThaiDonHang.DaHoanTien          // Admin đồng ý hoàn tiền
    },
            [TrangThaiDonHang.HoanThanh] = new List<string>
    {
        TrangThaiDonHang.YeuCauTraHang       // Khách yêu cầu hoàn đơn (Phần 1)
    },
            [TrangThaiDonHang.Huy] = new List<string>(),
            [TrangThaiDonHang.YeuCauTraHang] = new List<string>
    {
        TrangThaiDonHang.HoanThanh,
        TrangThaiDonHang.DaHoanTien
    },
            [TrangThaiDonHang.DaHoanTien] = new List<string>()
        };

        // Kiểm tra có được phép chuyển trạng thái không
        public bool CanTransition(string from, string to)
        {
            if (!AllowedTransitions.ContainsKey(from)) return false;
            return AllowedTransitions[from].Contains(to);
        }

        // Lấy các trạng thái có thể chuyển sang
        public List<string> GetAllowedNextStates(string current)
        {
            return AllowedTransitions.ContainsKey(current)
                ? AllowedTransitions[current]
                : new List<string>();
        }

        // ═══════════════════════════════════════════
        // KIỂM TRA KHOÁ MỀM 24H
        // ═══════════════════════════════════════════

        public async Task<bool> IsLockedAsync(int donHangId)
        {
            var donHang = await _context.DonHangs.FindAsync(donHangId);
            if (donHang == null) return true;

            // Trạng thái terminal luôn bị khoá cứng
            if (donHang.TrangThai == TrangThaiDonHang.Huy ||
                donHang.TrangThai == TrangThaiDonHang.DaHoanTien ||
                donHang.TrangThai == TrangThaiDonHang.HoanThanh)
                return true;

            // "Đã giao" → khoá sau 24h kể từ lúc đổi
            if (donHang.TrangThai == TrangThaiDonHang.DaGiao)
            {
                var lastChange = await _context.LichSuTrangThais
                    .Where(l => l.LoaiDoiTuong == "DonHang"
                        && l.DoiTuongId == donHangId
                        && l.TrangThaiMoi == TrangThaiDonHang.DaGiao)
                    .OrderByDescending(l => l.NgayDoi)
                    .FirstOrDefaultAsync();

                if (lastChange != null)
                {
                    var hoursSince = (DateTime.Now - lastChange.NgayDoi).TotalHours;
                    return hoursSince > 24;
                }
            }

            return false;
        }

        public async Task<double?> GetHoursRemainingForUndoAsync(int donHangId)
        {
            var donHang = await _context.DonHangs.FindAsync(donHangId);
            if (donHang?.TrangThai != TrangThaiDonHang.DaGiao) return null;

            var lastChange = await _context.LichSuTrangThais
                .Where(l => l.LoaiDoiTuong == "DonHang"
                    && l.DoiTuongId == donHangId
                    && l.TrangThaiMoi == TrangThaiDonHang.DaGiao)
                .OrderByDescending(l => l.NgayDoi)
                .FirstOrDefaultAsync();

            if (lastChange == null) return null;

            var hoursSince = (DateTime.Now - lastChange.NgayDoi).TotalHours;
            var remaining = 24 - hoursSince;
            return remaining > 0 ? remaining : 0;
        }

        // ═══════════════════════════════════════════
        // CẬP NHẬT TRẠNG THÁI + GHI LOG
        // ═══════════════════════════════════════════

        public async Task<(bool success, string message)> UpdateDonHangStatusAsync(
            int donHangId,
            string newStatus,
            string? lyDo = null,
            string? nguoiThucHien = null,
            bool skipValidation = false)
        {
            var donHang = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs)
                .FirstOrDefaultAsync(d => d.Id == donHangId);

            if (donHang == null)
                return (false, "Đơn hàng không tồn tại");

            var oldStatus = donHang.TrangThai;

            // Validate transition (trừ khi force)
            if (!skipValidation && !CanTransition(oldStatus, newStatus))
                return (false, $"Không thể chuyển từ '{oldStatus}' sang '{newStatus}'");

            // Check khoá mềm
            if (!skipValidation && await IsLockedAsync(donHangId))
                return (false, "Đơn hàng đã bị khoá, không thể thay đổi trạng thái");

            // Cập nhật trạng thái
            donHang.TrangThai = newStatus;

            // Ghi log
            _context.LichSuTrangThais.Add(new LichSuTrangThai
            {
                LoaiDoiTuong = "DonHang",
                DoiTuongId = donHangId,
                TrangThaiCu = oldStatus,
                TrangThaiMoi = newStatus,
                LyDo = lyDo,
                NguoiThucHien = nguoiThucHien ?? "Admin",
                NgayDoi = DateTime.Now
            });

            // Side effect: nếu hủy đơn → hoàn lại tồn kho
            if (newStatus == TrangThaiDonHang.Huy && oldStatus != TrangThaiDonHang.Huy)
            {
                await HoanTonKhoAsync(donHang);
            }

            await _context.SaveChangesAsync();

            // Tự động tạo thông báo cho khách
            await _thongBaoService.CreateOrderStatusNotificationAsync(donHang, newStatus, lyDo);

            return (true, "Cập nhật trạng thái thành công");
        }

        // Hoàn lại tồn kho khi hủy đơn
        private async Task HoanTonKhoAsync(DonHang donHang)
        {
            foreach (var ct in donHang.ChiTietDonHangs)
            {
                var sp = await _context.SanPhams.FirstOrDefaultAsync(s => s.Id == ct.SanPhamId);
                if (sp != null) sp.SoLuongTon += ct.SoLuong;
            }
        }

        // ═══════════════════════════════════════════
        // LẤY LỊCH SỬ THAY ĐỔI
        // ═══════════════════════════════════════════

        public async Task<List<LichSuTrangThai>> GetHistoryAsync(string loaiDoiTuong, int doiTuongId)
        {
            return await _context.LichSuTrangThais
                .Where(l => l.LoaiDoiTuong == loaiDoiTuong && l.DoiTuongId == doiTuongId)
                .OrderBy(l => l.NgayDoi)
                .ToListAsync();
        }

        // ═══════════════════════════════════════════
        // HELPER UI — TÊN HIỂN THỊ + MÀU SẮC
        // ═══════════════════════════════════════════

        public static (string icon, string color, string bgColor) GetStatusUI(string status)
        {
            return status switch
            {
                TrangThaiDonHang.ChoXacNhan => ("fa-hourglass-half", "#b8761e", "#fff8e1"),
                TrangThaiDonHang.DaXacNhan => ("fa-circle-check", "#1565c0", "#e3f2fd"),
                TrangThaiDonHang.DangGiao => ("fa-truck-fast", "#6a1b9a", "#f3e5f5"),
                TrangThaiDonHang.DaGiao => ("fa-box-archive", "#2e7d32", "#e8f5e9"),
                TrangThaiDonHang.GiaoThatBai => ("fa-triangle-exclamation", "#d63b1a", "#ffebee"),
                TrangThaiDonHang.Huy => ("fa-circle-xmark", "#c62828", "#ffebee"),
                TrangThaiDonHang.HoanThanh => ("fa-circle-check", "#1b5e20", "#c8e6c9"),
                TrangThaiDonHang.KhieuNai => ("fa-circle-exclamation", "#d84315", "#ffe0b2"),
                TrangThaiDonHang.YeuCauTraHang => ("fa-rotate-left", "#e65100", "#fff3e0"),
                TrangThaiDonHang.DaHoanTien => ("fa-money-bill-transfer", "#00695c", "#e0f2f1"),
                _ => ("fa-circle", "#666", "#f5f5f5")
            };
      
        }
        // ═══════════════════════════════════════════
        // KHÁCH XÁC NHẬN NHẬN HÀNG
        // ═══════════════════════════════════════════

        public async Task<(bool success, string message)> KhachXacNhanNhanHangAsync(int donHangId, string userId)
        {
            var donHang = await _context.DonHangs
                .FirstOrDefaultAsync(d => d.Id == donHangId && d.UserId == userId);

            if (donHang == null)
                return (false, "Không tìm thấy đơn hàng");

            if (donHang.TrangThai != TrangThaiDonHang.DaGiao)
                return (false, "Đơn không ở trạng thái 'Đã giao'");

            // Đánh dấu khách đã xác nhận
            donHang.KhachDaXacNhan = true;
            donHang.NgayKhachXacNhan = DateTime.Now;
            donHang.TrangThai = TrangThaiDonHang.HoanThanh;

            _context.LichSuTrangThais.Add(new LichSuTrangThai
            {
                LoaiDoiTuong = "DonHang",
                DoiTuongId = donHangId,
                TrangThaiCu = TrangThaiDonHang.DaGiao,
                TrangThaiMoi = TrangThaiDonHang.HoanThanh,
                LyDo = "Khách hàng xác nhận đã nhận hàng",
                NguoiThucHien = "Khách hàng",
                NgayDoi = DateTime.Now
            });

            await _context.SaveChangesAsync();

            // Tạo thông báo
            await _thongBaoService.CreateAsync(
                userId: userId,
                tieuDe: $"Đơn hàng #FS{donHangId:D6} đã hoàn thành",
                noiDung: "Cảm ơn bạn đã xác nhận! Hãy đánh giá sản phẩm để được hỗ trợ tốt hơn.",
                link: $"/DatHang/ThanhCong/{donHangId}",
                icon: "fa-circle-check",
                color: "#1b5e20",
                donHangId: donHangId
            );

            return (true, "Xác nhận thành công! Cảm ơn bạn đã mua hàng.");
        }

        // ═══════════════════════════════════════════
        // AUTO-CONFIRM SAU 3 NGÀY
        // ═══════════════════════════════════════════

        public async Task TryAutoConfirmAsync(int donHangId)
        {
            var donHang = await _context.DonHangs.FindAsync(donHangId);
            if (donHang == null || donHang.TrangThai != TrangThaiDonHang.DaGiao)
                return;

            // Tìm thời điểm chuyển sang "Đã giao"
            var daGiaoLog = await _context.LichSuTrangThais
                .Where(l => l.LoaiDoiTuong == "DonHang"
                    && l.DoiTuongId == donHangId
                    && l.TrangThaiMoi == TrangThaiDonHang.DaGiao)
                .OrderByDescending(l => l.NgayDoi)
                .FirstOrDefaultAsync();

            if (daGiaoLog == null) return;

            var daysSince = (DateTime.Now - daGiaoLog.NgayDoi).TotalDays;
            if (daysSince < 3) return;  // Chưa đủ 3 ngày

            // Auto-confirm
            donHang.KhachDaXacNhan = true;
            donHang.NgayKhachXacNhan = DateTime.Now;
            donHang.TrangThai = TrangThaiDonHang.HoanThanh;

            _context.LichSuTrangThais.Add(new LichSuTrangThai
            {
                LoaiDoiTuong = "DonHang",
                DoiTuongId = donHangId,
                TrangThaiCu = TrangThaiDonHang.DaGiao,
                TrangThaiMoi = TrangThaiDonHang.HoanThanh,
                LyDo = "Tự động hoàn thành sau 3 ngày không có phản hồi",
                NguoiThucHien = "Hệ thống",
                NgayDoi = DateTime.Now
            });

            await _context.SaveChangesAsync();

            // Thông báo cho khách
            if (!string.IsNullOrEmpty(donHang.UserId))
            {
                await _thongBaoService.CreateAsync(
                    userId: donHang.UserId,
                    tieuDe: $"Đơn hàng #FS{donHangId:D6} đã tự động hoàn thành",
                    noiDung: "Đơn đã được tự động đánh dấu hoàn thành sau 3 ngày. Bạn vẫn có thể yêu cầu hoàn đơn trong 7 ngày tới.",
                    link: $"/DatHang/ThanhCong/{donHangId}",
                    icon: "fa-circle-check",
                    color: "#1b5e20",
                    donHangId: donHangId
                );
            }
        }

        // Lấy số ngày còn lại để xác nhận
        public async Task<double?> GetDaysRemainingForConfirmAsync(int donHangId)
        {
            var donHang = await _context.DonHangs.FindAsync(donHangId);
            if (donHang?.TrangThai != TrangThaiDonHang.DaGiao) return null;

            var daGiaoLog = await _context.LichSuTrangThais
                .Where(l => l.LoaiDoiTuong == "DonHang"
                    && l.DoiTuongId == donHangId
                    && l.TrangThaiMoi == TrangThaiDonHang.DaGiao)
                .OrderByDescending(l => l.NgayDoi)
                .FirstOrDefaultAsync();

            if (daGiaoLog == null) return null;

            var daysSince = (DateTime.Now - daGiaoLog.NgayDoi).TotalDays;
            var remaining = 3 - daysSince;
            return remaining > 0 ? remaining : 0;
        }
    }
}