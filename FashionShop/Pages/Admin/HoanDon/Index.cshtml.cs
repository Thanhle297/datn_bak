using FashionShop.Data;
using FashionShop.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.HoanDon
{
    public class IndexModel : PageModel
    {
        private readonly FashionShopContext _context;

        public IndexModel(FashionShopContext context)
        {
            _context = context;
        }

        public List<YeuCauHoanDon> YeuCaus { get; set; } = new();
        public string CurrentFilter { get; set; } = "All";
        public int CountChoXuLy { get; set; }
        public int CountDaDuyet { get; set; }
        public int CountDaNhanHang { get; set; }
        public int CountDaHoanTien { get; set; }
        public int CountTuChoi { get; set; }

        public async Task OnGetAsync(string? filter)
        {
            CurrentFilter = filter ?? "All";

            var all = await _context.YeuCauHoanDons
                .Include(y => y.DonHang)
                .OrderByDescending(y => y.NgayTao)
                .ToListAsync();

            CountChoXuLy = all.Count(y => y.TrangThai == "Chờ xử lý");
            CountDaDuyet = all.Count(y => y.TrangThai == "Đã duyệt");
            CountDaNhanHang = all.Count(y => y.TrangThai == "Đã nhận hàng");
            CountDaHoanTien = all.Count(y => y.TrangThai == "Đã hoàn tiền");
            CountTuChoi = all.Count(y => y.TrangThai == "Từ chối");

            YeuCaus = CurrentFilter switch
            {
                "ChoXuLy" => all.Where(y => y.TrangThai == "Chờ xử lý").ToList(),
                "DaDuyet" => all.Where(y => y.TrangThai == "Đã duyệt").ToList(),
                "DaNhanHang" => all.Where(y => y.TrangThai == "Đã nhận hàng").ToList(),
                "DaHoanTien" => all.Where(y => y.TrangThai == "Đã hoàn tiền").ToList(),
                "TuChoi" => all.Where(y => y.TrangThai == "Từ chối").ToList(),
                _ => all
            };
        }
    }
}