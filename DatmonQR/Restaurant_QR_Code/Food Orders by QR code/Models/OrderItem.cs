using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace abc.Models
{
    public class OrderItem
    {
        [Key]
        public int OrderItemID { get; set; }

        public int OrderID { get; set; }

        public int MenuItemID { get; set; }

        [Required]
        public int Quantity { get; set; }

        [Required]
        public decimal Price { get; set; }

        [NotMapped]
        public decimal TotalAmount => Quantity * Price;

        public string Status { get; set; } = "Chưa làm";

        public string? Note { get; set; } 

        public Order Order { get; set; }

        public MenuItem MenuItem { get; set; }
    }
}
