using GrpcServer.Models;
using Microsoft.EntityFrameworkCore;
using GrpcServer.Data;

namespace GrpcServer.Repositories;

public class EfOrderRepository : IOrderRepository
{
    private readonly AppDbContext _db;

    public EfOrderRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Order?> GetByIdAsync(string id)
    {
        var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return null;
        order.Items = await _db.OrderItems.AsNoTracking().Where(i => i.OrderId == id).ToListAsync();
        return order;
    }

    public async Task<Order> CreateAsync(Order order)
    {
        order.Id = Guid.NewGuid().ToString();
        order.CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        order.UpdatedAt = order.CreatedAt;
        order.Status = OrderStatus.Pending;
        order.TotalAmount = order.Items.Sum(i => i.TotalPrice);
        foreach (var item in order.Items)
        {
            item.Id = Guid.NewGuid().ToString();
            item.OrderId = order.Id;
        }
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        return order;
    }

    public async Task<Order?> UpdateAsync(Order order)
    {
        var existing = await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == order.Id);
        if (existing == null) return null;

        // Ensure we are not tracking another instance of this order
        var tracked = _db.ChangeTracker.Entries<Order>()
            .FirstOrDefault(e => e.Entity.Id == order.Id && e.Entity != existing);
        if (tracked != null)
        {
            tracked.State = EntityState.Detached;
        }

        // Update scalar properties
        existing.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        existing.Status = order.Status;
        existing.Notes = order.Notes;
        existing.TotalAmount = order.Items.Sum(i => i.TotalPrice);

        // Replace items - remove existing and add new with proper keys
        if (existing.Items.Count > 0)
        {
            var snapshot = existing.Items.ToList();
            _db.OrderItems.RemoveRange(snapshot);
            existing.Items.Clear();
        }

        foreach (var item in order.Items)
        {
            var newItem = new OrderItem
            {
                Id = Guid.NewGuid().ToString(),
                OrderId = existing.Id,
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                TotalPrice = item.TotalPrice
            };
            existing.Items.Add(newItem);
        }
        
        await _db.SaveChangesAsync();

        // Ensure navigation collection is loaded with latest data
        await _db.Entry(existing).Collection(e => e.Items).LoadAsync();

        return existing;
    }

    public async Task<(List<Order> orders, int totalCount)> ListByCustomerAsync(string customerId, int pageSize, int pageNumber)
    {
        var query = _db.Orders.AsNoTracking().Where(o => o.CustomerId == customerId).OrderByDescending(o => o.CreatedAt);
        var totalCount = await query.CountAsync();
        var orders = await query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
        return (orders, totalCount);
    }

    public async Task<(List<Order> orders, int totalCount)> ListAsync(int pageSize, int pageNumber, OrderStatus? statusFilter)
    {
        var query = _db.Orders.AsNoTracking().AsQueryable();
        if (statusFilter.HasValue && statusFilter.Value != OrderStatus.Unspecified)
        {
            query = query.Where(o => o.Status == statusFilter.Value);
        }
        query = query.OrderByDescending(o => o.CreatedAt);
        var totalCount = await query.CountAsync();
        var orders = await query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
        return (orders, totalCount);
    }
}
