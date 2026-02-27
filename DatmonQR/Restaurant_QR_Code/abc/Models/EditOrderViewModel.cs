namespace abc.Models
{
    public class EditOrderViewModel
    {
        public Order Order { get; set; } = new Order();
        public List<MenuItem> AllMenuItems { get; set; } = new List<MenuItem>();
    }
}
