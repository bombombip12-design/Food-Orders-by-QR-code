namespace abc.Models
{
    public class OnlinePaymentViewModel
    {
        public List<int> OrderIDs { get; set; } = new();
        public List<OrderItem> AllOrderItems { get; set; } = new();
        public decimal TotalAmount { get; set; }
    }


}
