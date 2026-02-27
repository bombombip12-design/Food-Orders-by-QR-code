using System.ComponentModel.DataAnnotations;

namespace abc.Models
{
    public class Evaluate
    {
        [Key]
        public int EvaluateID { get; set; }

        public int OrderID { get; set; }

        [Range(1, 5)]
        public int? Rating { get; set; }

        public string EvaluateMessage { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public Order Order { get; set; }
    }
}
