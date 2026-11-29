using System.Globalization;

namespace ChudoObuvStore.Models
{
    public class OrderRecord
    {
        public int OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public int UserId { get; set; }
        public string CustomerFullName { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }

        public string OrderDateFormatted
        {
            get
            {
                return OrderDate.ToString("dd.MM.yyyy");
            }
        }

        public string TotalAmountFormatted
        {
            get
            {
                CultureInfo ruCulture = new CultureInfo("ru-RU");
                string formatted = TotalAmount.ToString("N2", ruCulture);
                return $"{formatted} ₽";
            }
        }
    }
}
