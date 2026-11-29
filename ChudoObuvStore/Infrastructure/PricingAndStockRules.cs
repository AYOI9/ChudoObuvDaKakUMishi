using System.IO;

namespace ChudoObuvStore.Infrastructure
{
    public static class PricingAndStockRules
    {
        private const decimal NoRecentOrdersMultiplier = 0.75m;
        private const int ManyStockThreshold = 5;
        private const int CriticalStockThreshold = 3;

        public static (DateTime StartDate, DateTime EndDate) GetPreviousCalendarMonthBounds(DateTime calculationDate)
        {
            // Для расчёта скидки 25% берём строго предыдущий календарный месяц относительно даты расчёта.
            DateTime firstDayOfCurrentMonth = new DateTime(calculationDate.Year, calculationDate.Month, 1);
            DateTime startDate = firstDayOfCurrentMonth.AddMonths(-1);
            DateTime endDate = firstDayOfCurrentMonth.AddDays(-1);
            return (startDate, endDate);
        }

        public static decimal CalculateDiscountedPrice(decimal basePrice, bool hasOrdersInPreviousMonth)
        {
            if (hasOrdersInPreviousMonth)
            {
                return Math.Round(basePrice, 2, MidpointRounding.AwayFromZero);
            }

            decimal discountedPrice = basePrice * NoRecentOrdersMultiplier;
            return Math.Round(discountedPrice, 2, MidpointRounding.AwayFromZero);
        }

        public static string GetStockStatusLabel(int totalStock)
        {
            if (totalStock > ManyStockThreshold)
            {
                return "много";
            }

            return "мало";
        }

        public static bool IsLowStockHighlighted(int totalStock)
        {
            return totalStock <= CriticalStockThreshold;
        }

        public static string ResolveShoeImagePath(string? imageFileName)
        {
            string mediaDirectory = Path.Combine(AppContext.BaseDirectory, "Media");
            string fallbackPath = Path.Combine(mediaDirectory, "picture.png");

            if (!string.IsNullOrWhiteSpace(imageFileName))
            {
                string candidatePath = Path.Combine(mediaDirectory, "Shoes", imageFileName.Trim());
                if (File.Exists(candidatePath))
                {
                    return candidatePath;
                }
            }

            if (File.Exists(fallbackPath))
            {
                return fallbackPath;
            }

            return "pack://application:,,,/Media/picture.png";
        }
    }
}
