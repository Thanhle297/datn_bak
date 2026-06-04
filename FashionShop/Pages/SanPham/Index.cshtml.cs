using FashionShop.Data;
using FashionShop.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Pages.SanPham
{
    public class IndexModel : PageModel
    {
        private readonly FashionShopContext _context;
        private const int PAGE_SIZE = 12;

        public IndexModel(FashionShopContext context)
        {
            _context = context;
        }

        // Filters
        [BindProperty(SupportsGet = true)] public int? DanhMucId { get; set; }
        [BindProperty(SupportsGet = true)] public string? GioiTinh { get; set; }
        [BindProperty(SupportsGet = true)] public string? GiaRange { get; set; }
        [BindProperty(SupportsGet = true)] public string? Search { get; set; }
        [BindProperty(SupportsGet = true)] public string? Sort { get; set; } = "newest";
        [BindProperty(SupportsGet = true, Name = "page")] public int CurrentPage { get; set; } = 1;

        // Data
        public List<Models.SanPham> Products { get; set; } = new();
        public List<Models.DanhMuc> AllCategories { get; set; } = new();
        public int TotalProducts { get; set; }
        public int TotalPages { get; set; }
        public string PageTitle { get; set; } = "Tất cả sản phẩm";

        public async Task OnGetAsync()
        {
            AllCategories = await _context.DanhMucs
                .Include(d => d.SanPhams)
                .OrderBy(d => d.Id)
                .ToListAsync();

            BuildPageTitle();

            var query = _context.SanPhams
                .Include(s => s.DanhMuc)
                .Where(s => s.IsActive)
                .AsQueryable();

            if (DanhMucId.HasValue)
                query = query.Where(s => s.DanhMucId == DanhMucId.Value);

            if (GioiTinh == "Nam")
                query = query.Where(s => s.GioiTinh == "Nam" || s.GioiTinh == "Unisex");
            else if (GioiTinh == "Nữ")
                query = query.Where(s => s.GioiTinh == "Nữ" || s.GioiTinh == "Unisex");

            if (!string.IsNullOrEmpty(GiaRange))
            {
                var parts = GiaRange.Split('-');
                if (parts.Length == 2 &&
                    decimal.TryParse(parts[0], out var min) &&
                    decimal.TryParse(parts[1], out var max))
                {
                    min *= 1000;
                    max *= 1000;
                    query = query.Where(s =>
                        (s.GiaKhuyenMai ?? s.Gia) >= min &&
                        (s.GiaKhuyenMai ?? s.Gia) <= max);
                }
            }

            if (!string.IsNullOrEmpty(Search))
                query = query.Where(s => s.TenSanPham.Contains(Search));

            query = Sort switch
            {
                "price-asc" => query.OrderBy(s => s.GiaKhuyenMai ?? s.Gia),
                "price-desc" => query.OrderByDescending(s => s.GiaKhuyenMai ?? s.Gia),
                "name" => query.OrderBy(s => s.TenSanPham),
                _ => query.OrderByDescending(s => s.NgayTao)
            };

            TotalProducts = await query.CountAsync();
            TotalPages = (int)Math.Ceiling((double)TotalProducts / PAGE_SIZE);
            if (CurrentPage < 1) CurrentPage = 1;
            if (CurrentPage > TotalPages && TotalPages > 0) CurrentPage = TotalPages;

            Products = await query
                .Skip((CurrentPage - 1) * PAGE_SIZE)
                .Take(PAGE_SIZE)
                .ToListAsync();
        }

        private void BuildPageTitle()
        {
            var parts = new List<string>();

            if (!string.IsNullOrEmpty(GioiTinh))
                parts.Add(GioiTinh.ToUpper());

            if (DanhMucId.HasValue)
            {
                var dm = AllCategories.FirstOrDefault(d => d.Id == DanhMucId.Value);
                if (dm != null) parts.Add(dm.TenDanhMuc.ToUpper());
            }

            PageTitle = parts.Count > 0 ? string.Join(" · ", parts) : "TẤT CẢ SẢN PHẨM";
        }

        public bool MatchGender(Models.SanPham sp)
        {
            if (string.IsNullOrEmpty(GioiTinh)) return true;
            if (GioiTinh == "Nam") return sp.GioiTinh == "Nam" || sp.GioiTinh == "Unisex";
            if (GioiTinh == "Nữ") return sp.GioiTinh == "Nữ" || sp.GioiTinh == "Unisex";
            return true;
        }

        public string BuildQuery(
            int? danhMucId = null,
            string? gioiTinh = null,
            string? giaRange = null,
            string? sort = null,
            int? page = null,
            bool resetDanhMuc = false,
            bool resetGioiTinh = false,
            bool resetGiaRange = false)
        {
            var dm = danhMucId ?? DanhMucId;
            var gt = gioiTinh ?? GioiTinh;
            var gr = giaRange ?? GiaRange;
            var sr = sort ?? Sort;
            var pg = page ?? 1;
            var sc = Search;

            if (resetDanhMuc) dm = null;
            if (resetGioiTinh) gt = null;
            if (resetGiaRange) gr = null;

            var qs = new List<string>();
            if (dm.HasValue) qs.Add($"danhMucId={dm.Value}");
            if (!string.IsNullOrEmpty(gt)) qs.Add($"gioiTinh={Uri.EscapeDataString(gt)}");
            if (!string.IsNullOrEmpty(gr)) qs.Add($"giaRange={gr}");
            if (!string.IsNullOrEmpty(sc)) qs.Add($"search={Uri.EscapeDataString(sc)}");
            if (!string.IsNullOrEmpty(sr) && sr != "newest") qs.Add($"sort={sr}");
            if (pg > 1) qs.Add($"page={pg}");

            return string.Join("&", qs);
        }
    }
}