using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace abc.Models
{
    public class Category
    {
        [Key]
        public int CategoryID { get; set; }

        [StringLength(100)]
        public string CategoryName { get; set; } = string.Empty;

        [JsonIgnore]
        public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
    }
}
