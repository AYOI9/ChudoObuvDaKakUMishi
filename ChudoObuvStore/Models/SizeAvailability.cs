using System.Globalization;

namespace ChudoObuvStore.Models
{
    public class SizeAvailability
    {
        public int StockItemId { get; set; }
        public int SizeId { get; set; }
        public decimal SizeValue { get; set; }
        public int AvailableQuantity { get; set; }

        public bool IsAvailable
        {
            get
            {
                return AvailableQuantity > 0;
            }
        }

        public string SizeText
        {
            get
            {
                return SizeValue.ToString("0.#", CultureInfo.InvariantCulture);
            }
        }

        public string DisplayText
        {
            get
            {
                if (AvailableQuantity > 0)
                {
                    return $"{SizeText} — в наличии {AvailableQuantity} шт.";
                }

                return $"{SizeText} — нет в наличии";
            }
        }
    }
}
