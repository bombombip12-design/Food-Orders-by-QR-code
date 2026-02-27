using System.ComponentModel.DataAnnotations;

namespace abc.Models
{
    public class Payment
    {
        [Key]
        public int PaymentID { get; set; }

        public int OrderID { get; set; }

        [Required]
        public decimal Amount { get; set; }

        [Required]
        public string Method { get; set; }

        [Required]
        public string Status { get; set; } = "Chưa thanh toán";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public Order Order { get; set; }
    }
}
