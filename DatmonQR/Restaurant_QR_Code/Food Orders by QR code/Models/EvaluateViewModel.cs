namespace abc.Models
{
    public class EvaluateViewModel
    {
        public int EvaluateID { get; set; }
        public int OrderID { get; set; }
        public string CustomerName { get; set; }
        public string TableNumber { get; set; }
        public int Rating { get; set; }
        public string EvaluateMessage { get; set; }
        public DateTime CreatedAt { get; set; }
    }

}
