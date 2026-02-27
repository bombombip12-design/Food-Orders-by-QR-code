using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace abc.Models
{
    public class MenuItem
    {
        [Key]
        public int MenuItemID { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        [Required]
        public decimal Price { get; set; }

        public string ImageUrl { get; set; } = string.Empty;

        [Required]
        public int CategoryID { get; set; }

        [JsonIgnore]
        public Category Category { get; set; }

        public bool IsAvailable { get; set; } = true;

        [JsonIgnore]
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}
