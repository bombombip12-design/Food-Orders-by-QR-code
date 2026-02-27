using System.ComponentModel.DataAnnotations;

namespace abc.Models
{
    public class Table
    {
        [Key]
        public int TableID { get; set; }

        [Required, StringLength(20)]
        public string TableNumber { get; set; } = string.Empty;

        public string QRCodeUrl { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string Status { get; set; } = "Bàn trống";

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}

