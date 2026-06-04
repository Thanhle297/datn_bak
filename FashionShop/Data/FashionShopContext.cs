using FashionShop.Models;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Data
{
    public class FashionShopContext : DbContext
    {
        public FashionShopContext(DbContextOptions<FashionShopContext> options)
            : base(options)
        {
        }

        public DbSet<DanhMuc> DanhMucs { get; set; }
        public DbSet<SanPham> SanPhams { get; set; }
        public DbSet<DonHang> DonHangs { get; set; }
        public DbSet<ChiTietDonHang> ChiTietDonHangs { get; set; }
        public DbSet<MaGiamGia> MaGiamGias { get; set; }
        public DbSet<Banner> Banners { get; set; }
        public DbSet<BienTheSanPham> BienTheSanPhams { get; set; }
        public DbSet<GioHangDB> GioHangDBs { get; set; }
        public DbSet<DanhGia> DanhGias { get; set; }
        public DbSet<LichSuTrangThai> LichSuTrangThais { get; set; }
        public DbSet<ThongBao> ThongBaos { get; set; }
        public DbSet<KhieuNai> KhieuNais { get; set; }
        public DbSet<YeuCauHoanDon> YeuCauHoanDons { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // DanhMuc - SanPham (1 - nhiều)
            modelBuilder.Entity<SanPham>()
                .HasOne(s => s.DanhMuc)
                .WithMany(d => d.SanPhams)
                .HasForeignKey(s => s.DanhMucId);

            // DonHang - ChiTietDonHang (1 - nhiều)
            modelBuilder.Entity<ChiTietDonHang>()
                .HasOne(c => c.DonHang)
                .WithMany(d => d.ChiTietDonHangs)
                .HasForeignKey(c => c.DonHangId);

            // SanPham - ChiTietDonHang (1 - nhiều)
            modelBuilder.Entity<ChiTietDonHang>()
                .HasOne(c => c.SanPham)
                .WithMany(s => s.ChiTietDonHangs)
                .HasForeignKey(c => c.SanPhamId);

            // BienThe - SanPham (nhiều - 1)
            modelBuilder.Entity<BienTheSanPham>()
                .HasOne(b => b.SanPham)
                .WithMany(s => s.BienThes)
                .HasForeignKey(b => b.SanPhamId)
                .OnDelete(DeleteBehavior.Cascade);
            // GioHangDB - SanPham
            modelBuilder.Entity<GioHangDB>()
                .HasOne(g => g.SanPham)
                .WithMany()
                .HasForeignKey(g => g.SanPhamId)
                .OnDelete(DeleteBehavior.Cascade);
            // DanhGia - SanPham
            modelBuilder.Entity<DanhGia>()
                .HasOne(d => d.SanPham)
                .WithMany()
                .HasForeignKey(d => d.SanPhamId)
                .OnDelete(DeleteBehavior.Cascade);
            // KhieuNai - DonHang
            modelBuilder.Entity<KhieuNai>()
                .HasOne(k => k.DonHang)
                .WithMany()
                .HasForeignKey(k => k.DonHangId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<YeuCauHoanDon>()
                .HasOne(y => y.DonHang)
                .WithMany()
                .HasForeignKey(y => y.DonHangId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}