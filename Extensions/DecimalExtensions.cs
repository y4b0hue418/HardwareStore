namespace HardwareStore.Extensions
{
    public static class DecimalExtensions
    {
        public static string ToPriceString(this decimal price, string currency = "₽")
        {
            return $"{price.ToString("N0").Replace(",", " ")} {currency}";
        }

        public static string ToPriceString(this decimal? price, string currency = "₽")
        {
            return price.HasValue ? price.Value.ToPriceString(currency) : string.Empty;
        }
    }
}