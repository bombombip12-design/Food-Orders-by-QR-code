namespace abc.Models
{
    public class OrderItemViewModel
    {
        public int MenuItemID { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public string? Note { get; set; }

    }

    public class OrderViewModel
    {
        public int TableID { get; set; }
        public decimal TotalPrice { get; set; }
        public List<OrderItemViewModel> Items { get; set; } = new List<OrderItemViewModel>();
    }


}
