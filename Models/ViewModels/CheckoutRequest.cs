namespace HardwareStore.Models.ViewModels
{
    public class CheckoutRequest
    {
        public string? Notes { get; set; }
        public string PaymentMethod { get; set; } = "Оплата при получении";
    }
}