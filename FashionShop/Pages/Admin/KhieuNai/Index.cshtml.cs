using FashionShop.Data;
using FashionShop.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.Admin.KhieuNai
{
    public class IndexModel : PageModel
    {
        private readonly FashionShopContext _context;

        public IndexModel(FashionShopContext context)
        {
            _context = context;
        }

        public List<Models.KhieuNai> KhieuNais { get; set; } = new();
        public string CurrentFilter { get; set; } = "All";
        public int CountChoXuLy { get; set; }
        public int CountDaGiaiQuyet { get; set; }
        public int CountDaHoanTien { get; set; }

        public async Task OnGetAsync(string? filter)
        {
            CurrentFilter = filter ?? "All";

            var all = await _context.KhieuNais
                .Include(k => k.DonHang)
                .OrderByDescending(k => k.NgayTao)
                .ToListAsync();

            CountChoXuLy = all.Count(k => k.TrangThai == "Chờ xử lý");
            CountDaGiaiQuyet = all.Count(k => k.TrangThai == "Đã giải quyết");
            CountDaHoanTien = all.Count(k => k.TrangThai == "Đã hoàn tiền");

            KhieuNais = CurrentFilter switch
            {
                "ChoXuLy" => all.Where(k => k.TrangThai == "Chờ xử lý").ToList(),
                "DaGiaiQuyet" => all.Where(k => k.TrangThai == "Đã giải quyết").ToList(),
                "DaHoanTien" => all.Where(k => k.TrangThai == "Đã hoàn tiền").ToList(),
                _ => all
            };
        }
    }
}