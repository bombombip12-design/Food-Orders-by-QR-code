namespace abc.Data.DTOs
{
    public class OrderRequestDTO
    {
        public int TableID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        public List<OrderItemDTO> Items { get; set; } = new List<OrderItemDTO>();
    }
}
