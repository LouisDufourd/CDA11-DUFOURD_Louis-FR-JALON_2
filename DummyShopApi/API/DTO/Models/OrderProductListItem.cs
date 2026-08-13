namespace DummyShopApi.API.DTO.Models
{
    public class OrderProductListItem
    {
        public int Id { get; set; }
        public string Status { get; set; }
        public int Quantity { get; set; }

        public OrderProductListItem(int id, string status, int quantity)
        {
            Id = id;
            Status = status;
            Quantity = quantity;
        }
    }
}
