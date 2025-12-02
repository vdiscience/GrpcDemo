namespace GrpcServer.Models;

public class Order
{
    public string Id { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public double TotalAmount { get; set; }
    public long CreatedAt { get; set; }
    public long UpdatedAt { get; set; }
    public string Notes { get; set; } = string.Empty;
}

public class OrderItem
{
    public string Id { get; set; } = string.Empty;
    public string OrderId { get; set; } = string.Empty;
    public string ProductId { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public double UnitPrice { get; set; }
    public double TotalPrice { get; set; }
}

public enum OrderStatus
{
    Unspecified = 0,
    Pending = 1,
    Confirmed = 2,
    Processing = 3,
    Shipped = 4,
    Delivered = 5,
    Cancelled = 6
}
