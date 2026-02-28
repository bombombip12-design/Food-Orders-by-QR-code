using System.ComponentModel.DataAnnotations;

namespace abc.Models
{
    public class Order
    {
        [Key]
        public int OrderID { get; set; }

        public int TableID { get; set; }

        public int CustomerID { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Chờ xác nhận món";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? EndedAt { get; set; }

        public Table Table { get; set; }

        public Customer Customer { get; set; }

        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

        public ICollection<Payment> Payments { get; set; } = new List<Payment>();

        public ICollection<Evaluate> Evaluates { get; set; } = new List<Evaluate>();

    }
}
