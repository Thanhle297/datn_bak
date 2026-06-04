namespace FashionShop.Services
{
    public class ShippingService
    {
        // ✨ So sánh bằng TÊN thay vì code (chống sai khác leading zero)
        private const string HANOI_NAME = "Thành phố Hà Nội";

        // 12 quận NỘI THÀNH Hà Nội - FREE SHIP
        private static readonly HashSet<string> HANOI_INNER_DISTRICTS = new(StringComparer.OrdinalIgnoreCase)
        {
            "Quận Ba Đình",
            "Quận Hoàn Kiếm",
            "Quận Tây Hồ",
            "Quận Long Biên",
            "Quận Cầu Giấy",
            "Quận Đống Đa",
            "Quận Hai Bà Trưng",
            "Quận Hoàng Mai",
            "Quận Thanh Xuân",
            "Quận Hà Đông",
            "Quận Nam Từ Liêm",
            "Quận Bắc Từ Liêm"
        };

        public const decimal FREE_SHIP = 0;
        public const decimal HANOI_OUTER_SHIP = 30_000;
        public const decimal OTHER_PROVINCE_SHIP = 50_000;

        /// <summary>
        /// Tính phí ship dựa trên TÊN tỉnh và TÊN quận/huyện
        /// </summary>
        public ShippingResult CalculateShipping(string? tinhName, string? huyenName)
        {
            // ✨ Chưa chọn tỉnh → 0đ + chưa thông báo gì
            if (string.IsNullOrWhiteSpace(tinhName))
            {
                return new ShippingResult
                {
                    Fee = 0,
                    AreaType = "unknown",
                    AreaName = "Vui lòng chọn địa chỉ"
                };
            }

            // Không phải Hà Nội → 50k
            if (!tinhName.Equals(HANOI_NAME, StringComparison.OrdinalIgnoreCase))
            {
                return new ShippingResult
                {
                    Fee = OTHER_PROVINCE_SHIP,
                    AreaType = "other_province",
                    AreaName = "Tỉnh thành khác"
                };
            }

            // Hà Nội + chọn nội thành → FREE
            if (!string.IsNullOrWhiteSpace(huyenName)
                && HANOI_INNER_DISTRICTS.Contains(huyenName.Trim()))
            {
                return new ShippingResult
                {
                    Fee = FREE_SHIP,
                    AreaType = "hanoi_inner",
                    AreaName = "Nội thành Hà Nội"
                };
            }

            // Hà Nội + ngoại thành (hoặc chưa chọn huyện) → 30k
            return new ShippingResult
            {
                Fee = HANOI_OUTER_SHIP,
                AreaType = "hanoi_outer",
                AreaName = string.IsNullOrWhiteSpace(huyenName)
                    ? "Hà Nội (chọn quận/huyện để tính chính xác)"
                    : "Ngoại thành Hà Nội"
            };
        }
    }

    public class ShippingResult
    {
        public decimal Fee { get; set; }
        public string AreaType { get; set; } = "";
        public string AreaName { get; set; } = "";
    }
}