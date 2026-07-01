namespace Order.API.Models
{
    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public Order? Order { get; set; }

        // مش هنعمل Foreign Key حقيقي على Product لأنه في Service تاني (Catalog.API)
        // هنخزن بس الـ ProductId والبيانات اللي احتجناها وقت الطلب
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
    }
}