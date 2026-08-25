namespace DummyShopApi.DAL.Entities
{
    public class OrderStatus: IEntity
    {
        public int OrderStatusId { get; set; }
        public string Label { get; set; }
    }
}
