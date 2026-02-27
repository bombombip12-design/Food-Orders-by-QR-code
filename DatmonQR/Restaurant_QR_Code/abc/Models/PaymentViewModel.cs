namespace abc.Models
{
    public class PaymentViewModel
    {
        public int OrderID { get; set; }
        public decimal Amount { get; set; }
        public string Method { get; set; } 
        public string Status { get; set; }
    }
}
