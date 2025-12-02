using GrpcServer.Models;

namespace GrpcServer.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(string id);
    Task<Order> CreateAsync(Order order);
    Task<Order?> UpdateAsync(Order order);
    Task<(List<Order> orders, int totalCount)> ListByCustomerAsync(string customerId, int pageSize, int pageNumber);
    Task<(List<Order> orders, int totalCount)> ListAsync(int pageSize, int pageNumber, OrderStatus? statusFilter);
}

public class InMemoryOrderRepository : IOrderRepository
{
    private readonly Dictionary<string, Order> _orders = new();
    private readonly SemaphoreSlim _lock = new(1, 1);

    public async Task<Order?> GetByIdAsync(string id)
    {
        await _lock.WaitAsync();
        try
        {
            return _orders.TryGetValue(id, out var order) ? order : null;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Order> CreateAsync(Order order)
    {
        await _lock.WaitAsync();
        try
        {
            order.Id = Guid.NewGuid().ToString();
            order.CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            order.UpdatedAt = order.CreatedAt;
            order.Status = OrderStatus.Pending;
            
            // Calculate total amount
            order.TotalAmount = order.Items.Sum(i => i.TotalPrice);
            
            _orders[order.Id] = order;
            return order;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Order?> UpdateAsync(Order order)
    {
        await _lock.WaitAsync();
        try
        {
            if (!_orders.ContainsKey(order.Id))
            {
                return null;
            }
            
            order.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            _orders[order.Id] = order;
            return order;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<(List<Order> orders, int totalCount)> ListByCustomerAsync(string customerId, int pageSize, int pageNumber)
    {
        await _lock.WaitAsync();
        try
        {
            var customerOrders = _orders.Values
                .Where(o => o.CustomerId == customerId)
                .OrderByDescending(o => o.CreatedAt)
                .ToList();
                
            var totalCount = customerOrders.Count;
            
            var orders = customerOrders
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();
                
            return (orders, totalCount);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<(List<Order> orders, int totalCount)> ListAsync(int pageSize, int pageNumber, OrderStatus? statusFilter)
    {
        await _lock.WaitAsync();
        try
        {
            var query = _orders.Values.AsEnumerable();
            
            if (statusFilter.HasValue && statusFilter.Value != OrderStatus.Unspecified)
            {
                query = query.Where(o => o.Status == statusFilter.Value);
            }
            
            var allOrders = query.OrderByDescending(o => o.CreatedAt).ToList();
            var totalCount = allOrders.Count;
            
            var orders = allOrders
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();
                
            return (orders, totalCount);
        }
        finally
        {
            _lock.Release();
        }
    }
}
