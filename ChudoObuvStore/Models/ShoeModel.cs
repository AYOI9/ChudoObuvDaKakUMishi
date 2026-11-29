using System.Globalization;

namespace ChudoObuvStore.Models
{
    public class ShoeModel
    {
        public int ProductId { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string SubcategoryName { get; set; } = string.Empty;
        public string ManufacturerName { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Composition { get; set; } = string.Empty;
        public string ImageFileName { get; set; } = string.Empty;
        public string ImageFullPath { get; set; } = string.Empty;
        public decimal BasePrice { get; set; }
        public decimal FinalPrice { get; set; }
        public bool HasDiscount { get; set; }
        public int TotalStock { get; set; }
        public string StockStatusText { get; set; } = string.Empty;
        public bool IsLowStockHighlight { get; set; }

        public string TitleLine
        {
            get
            {
                return $"{ManufacturerName} | {ProductName}";
            }
        }

        public string BasePriceFormatted
        {
            get
            {
                CultureInfo ruCulture = new CultureInfo("ru-RU");
                string formatted = BasePrice.ToString("N2", ruCulture);
                return $"{formatted} ₽";
            }
        }

        public string FinalPriceFormatted
        {
            get
            {
                CultureInfo ruCulture = new CultureInfo("ru-RU");
                string formatted = FinalPrice.ToString("N2", ruCulture);
                return $"{formatted} ₽";
            }
        }
    }
}
