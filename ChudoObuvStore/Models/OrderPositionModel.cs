using System.Globalization;

namespace ChudoObuvStore.Models
{
    public class OrderPositionModel
    {
        public int OrderItemId { get; set; }
        public int OrderId { get; set; }
        public int StockItemId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ManufacturerName { get; set; } = string.Empty;
        public decimal SizeValue { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }

        public string ModelDisplayText
        {
            get
            {
                return $"{ProductName} ({ManufacturerName})";
            }
        }

        public string SizeText
        {
            get
            {
                return SizeValue.ToString("0.#", CultureInfo.InvariantCulture);
            }
        }

        public decimal LineTotal
        {
            get
            {
                return UnitPrice * Quantity;
            }
        }

        public string UnitPriceFormatted
        {
            get
            {
                CultureInfo ruCulture = new CultureInfo("ru-RU");
                string formatted = UnitPrice.ToString("N2", ruCulture);
                return $"{formatted} ₽";
            }
        }

        public string LineTotalFormatted
        {
            get
            {
                CultureInfo ruCulture = new CultureInfo("ru-RU");
                string formatted = LineTotal.ToString("N2", ruCulture);
                return $"{formatted} ₽";
            }
        }
    }
}
