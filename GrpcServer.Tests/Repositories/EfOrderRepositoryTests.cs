using System;
using System.Linq;
using System.Threading.Tasks;
using GrpcServer.Data;
using GrpcServer.Models;
using GrpcServer.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GrpcServer.Tests.Repositories;

public class EfOrderRepositoryTests
{
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"OrdersDb_{Guid.NewGuid()}")
            .Options;
        return new AppDbContext(options);
    }

    private static EfOrderRepository CreateRepository(AppDbContext db) => new(db);

    [Fact]
    public async Task CreateAsync_Should_Create_Order_With_Items_And_Totals()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        var order = new Order
        {
            CustomerId = "cust-1",
            Notes = "Test order",
            Items =
            [
                new OrderItem { ProductId = "p1", ProductName = "Item 1", Quantity = 2, UnitPrice = 10, TotalPrice = 20 },
                new OrderItem { ProductId = "p2", ProductName = "Item 2", Quantity = 1, UnitPrice = 5, TotalPrice = 5 }
            ]
        };

        var created = await repo.CreateAsync(order);

        Assert.False(string.IsNullOrWhiteSpace(created.Id));
        Assert.Equal(OrderStatus.Pending, created.Status);
        Assert.True(created.CreatedAt > 0);
        Assert.Equal(created.CreatedAt, created.UpdatedAt);
        Assert.Equal(25, created.TotalAmount);
        Assert.Equal(2, created.Items.Count);
        Assert.All(created.Items, i => Assert.Equal(created.Id, i.OrderId));
        Assert.All(created.Items, i => Assert.False(string.IsNullOrWhiteSpace(i.Id)));

        // Verify persisted
        var fromDb = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == created.Id);
        Assert.NotNull(fromDb);
        Assert.Equal(2, fromDb!.Items.Count);
    }

    [Fact]
    public async Task CreateAsync_Should_Create_Order_Without_Items()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        var order = new Order
        {
            CustomerId = "cust-empty",
            Notes = "Empty order",
            Items = []
        };

        var created = await repo.CreateAsync(order);

        Assert.False(string.IsNullOrWhiteSpace(created.Id));
        Assert.Equal(OrderStatus.Pending, created.Status);
        Assert.Equal(0, created.TotalAmount);
        Assert.Empty(created.Items);
    }

    [Fact]
    public async Task GetByIdAsync_Should_Return_Order_With_Items()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        // Seed an order
        var seed = await repo.CreateAsync(new Order
        {
            CustomerId = "cust-2",
            Items = [ new OrderItem { ProductId = "p1", ProductName = "Item 1", Quantity = 1, UnitPrice = 3, TotalPrice = 3 } ]
        });

        var fetched = await repo.GetByIdAsync(seed.Id);

        Assert.NotNull(fetched);
        Assert.Single(fetched!.Items);
        Assert.Equal(seed.TotalAmount, fetched.TotalAmount);
    }

    [Fact]
    public async Task GetByIdAsync_Should_Return_Null_When_Order_Not_Found()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        var fetched = await repo.GetByIdAsync("non-existent-id");

        Assert.Null(fetched);
    }

    [Fact]
    public async Task UpdateAsync_Should_Replace_Items_And_Update_Timestamps()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        var created = await repo.CreateAsync(new Order
        {
            CustomerId = "cust-3",
            Items = [ new OrderItem { ProductId = "p1", ProductName = "Item 1", Quantity = 1, UnitPrice = 10, TotalPrice = 10 } ]
        });

        // Create a detached updated copy to simulate typical update flow
        var toUpdate = new Order
        {
            Id = created.Id,
            CustomerId = created.CustomerId,
            Status = OrderStatus.Confirmed,
            Notes = created.Notes,
            Items = [ new OrderItem { ProductId = "p2", ProductName = "Item 2", Quantity = 2, UnitPrice = 7.5, TotalPrice = 15 } ]
        };

        var updated = await repo.UpdateAsync(toUpdate);

        Assert.NotNull(updated);
        Assert.Equal(OrderStatus.Confirmed, updated!.Status);
        Assert.True(updated.UpdatedAt >= created.CreatedAt);
        Assert.Single(updated.Items);
        Assert.Equal("p2", updated.Items[0].ProductId);

        // Ensure old items removed from context
        var itemsCount = await db.OrderItems.CountAsync(i => i.OrderId == updated.Id);
        Assert.Equal(1, itemsCount);
    }

    [Fact]
    public async Task UpdateAsync_Should_Return_Null_When_Order_Not_Found()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        var toUpdate = new Order
        {
            Id = "non-existent",
            CustomerId = "cust-1",
            Status = OrderStatus.Confirmed,
            Items = []
        };

        var updated = await repo.UpdateAsync(toUpdate);

        Assert.Null(updated);
    }

    [Fact]
    public async Task UpdateAsync_Should_Update_TotalAmount_Correctly()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        var created = await repo.CreateAsync(new Order
        {
            CustomerId = "cust-4",
            Items = [ new OrderItem { ProductId = "p1", ProductName = "Item 1", Quantity = 1, UnitPrice = 10, TotalPrice = 10 } ]
        });

        var toUpdate = new Order
        {
            Id = created.Id,
            CustomerId = created.CustomerId,
            Status = created.Status,
            Notes = created.Notes,
            Items =
            [
                new OrderItem { ProductId = "p1", ProductName = "Item 1", Quantity = 2, UnitPrice = 10, TotalPrice = 20 },
                new OrderItem { ProductId = "p2", ProductName = "Item 2", Quantity = 3, UnitPrice = 5, TotalPrice = 15 }
            ]
        };

        var updated = await repo.UpdateAsync(toUpdate);

        Assert.NotNull(updated);
        Assert.Equal(35, updated!.TotalAmount);
        Assert.Equal(2, updated.Items.Count);
    }

    [Fact]
    public async Task ListByCustomerAsync_Should_Paginate_And_Return_Total()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        // Seed multiple orders for 2 customers
        for (int i = 0; i < 15; i++)
        {
            await repo.CreateAsync(new Order
            {
                CustomerId = i % 2 == 0 ? "cust-A" : "cust-B",
                Items = [ new OrderItem { ProductId = "p", ProductName = "Item", Quantity = 1, UnitPrice = 1, TotalPrice = 1 } ]
            });
        }

        var (ordersA, totalA) = await repo.ListByCustomerAsync("cust-A", pageSize: 5, pageNumber: 2);

        Assert.Equal(8, totalA); // 0..14 even indexes -> 8 orders
        Assert.Equal(3, ordersA.Count);
        Assert.True(ordersA.SequenceEqual(ordersA.OrderByDescending(o => o.CreatedAt)));
    }

    [Fact]
    public async Task ListByCustomerAsync_Should_Return_Empty_When_No_Orders()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        var (orders, total) = await repo.ListByCustomerAsync("cust-nonexistent", pageSize: 10, pageNumber: 1);

        Assert.Empty(orders);
        Assert.Equal(0, total);
    }

    [Fact]
    public async Task ListByCustomerAsync_Should_Order_By_CreatedAt_Descending()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        var order1 = await repo.CreateAsync(new Order { CustomerId = "cust-order", Items = [ new OrderItem { ProductId = "p", ProductName = "Item", Quantity = 1, UnitPrice = 1, TotalPrice = 1 } ] });
        await Task.Delay(10);
        var order2 = await repo.CreateAsync(new Order { CustomerId = "cust-order", Items = [ new OrderItem { ProductId = "p", ProductName = "Item", Quantity = 1, UnitPrice = 1, TotalPrice = 1 } ] });
        await Task.Delay(10);
        var order3 = await repo.CreateAsync(new Order { CustomerId = "cust-order", Items = [ new OrderItem { ProductId = "p", ProductName = "Item", Quantity = 1, UnitPrice = 1, TotalPrice = 1 } ] });

        var (orders, total) = await repo.ListByCustomerAsync("cust-order", pageSize: 10, pageNumber: 1);

        Assert.Equal(3, total);
        Assert.Equal(3, orders.Count);
        Assert.True(orders[0].CreatedAt >= orders[1].CreatedAt);
        Assert.True(orders[1].CreatedAt >= orders[2].CreatedAt);
    }

    [Fact]
    public async Task ListAsync_Should_Filter_By_Status_When_Provided()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        // Seed mixed statuses
        var o1 = await repo.CreateAsync(new Order { CustomerId = "x", Items = [ new OrderItem { ProductId = "p", ProductName = "Item", Quantity = 1, UnitPrice = 2, TotalPrice = 2 } ] });
        var o2 = await repo.CreateAsync(new Order { CustomerId = "x", Items = [ new OrderItem { ProductId = "p", ProductName = "Item", Quantity = 1, UnitPrice = 3, TotalPrice = 3 } ] });
        var o3 = await repo.CreateAsync(new Order { CustomerId = "x", Items = [ new OrderItem { ProductId = "p", ProductName = "Item", Quantity = 1, UnitPrice = 4, TotalPrice = 4 } ] });

        var toProcess = new Order { Id = o2.Id, CustomerId = o2.CustomerId, Status = OrderStatus.Processing, Notes = o2.Notes, Items = o2.Items.Select(i => new OrderItem { ProductId = i.ProductId, ProductName = i.ProductName, Quantity = i.Quantity, UnitPrice = i.UnitPrice, TotalPrice = i.TotalPrice }).ToList() };
        await repo.UpdateAsync(toProcess);

        var (all, totalAll) = await repo.ListAsync(pageSize: 10, pageNumber: 1, statusFilter: null);
        Assert.Equal(3, totalAll);
        Assert.Equal(3, all.Count);

        var (processingOnly, totalProcessing) = await repo.ListAsync(pageSize: 10, pageNumber: 1, statusFilter: OrderStatus.Processing);
        Assert.Equal(1, totalProcessing);
        Assert.Single(processingOnly);
        Assert.All(processingOnly, o => Assert.Equal(OrderStatus.Processing, o.Status));
    }

    [Fact]
    public async Task ListAsync_Should_Return_All_When_No_Status_Filter()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        await repo.CreateAsync(new Order { CustomerId = "x", Items = [ new OrderItem { ProductId = "p", ProductName = "Item", Quantity = 1, UnitPrice = 1, TotalPrice = 1 } ] });
        await repo.CreateAsync(new Order { CustomerId = "y", Items = [ new OrderItem { ProductId = "p", ProductName = "Item", Quantity = 1, UnitPrice = 1, TotalPrice = 1 } ] });

        var (orders, total) = await repo.ListAsync(pageSize: 10, pageNumber: 1, statusFilter: null);

        Assert.Equal(2, total);
        Assert.Equal(2, orders.Count);
    }

    [Fact]
    public async Task ListAsync_Should_Return_Empty_When_No_Matching_Status()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        await repo.CreateAsync(new Order { CustomerId = "x", Items = [ new OrderItem { ProductId = "p", ProductName = "Item", Quantity = 1, UnitPrice = 1, TotalPrice = 1 } ] });

        var (orders, total) = await repo.ListAsync(pageSize: 10, pageNumber: 1, statusFilter: OrderStatus.Delivered);

        Assert.Empty(orders);
        Assert.Equal(0, total);
    }

    [Fact]
    public async Task ListAsync_Should_Order_By_CreatedAt_Descending()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        var order1 = await repo.CreateAsync(new Order { CustomerId = "x", Items = [ new OrderItem { ProductId = "p", ProductName = "Item", Quantity = 1, UnitPrice = 1, TotalPrice = 1 } ] });
        await Task.Delay(10);
        var order2 = await repo.CreateAsync(new Order { CustomerId = "y", Items = [ new OrderItem { ProductId = "p", ProductName = "Item", Quantity = 1, UnitPrice = 1, TotalPrice = 1 } ] });
        await Task.Delay(10);
        var order3 = await repo.CreateAsync(new Order { CustomerId = "z", Items = [ new OrderItem { ProductId = "p", ProductName = "Item", Quantity = 1, UnitPrice = 1, TotalPrice = 1 } ] });

        var (orders, total) = await repo.ListAsync(pageSize: 10, pageNumber: 1, statusFilter: null);

        Assert.Equal(3, total);
        Assert.Equal(3, orders.Count);
        Assert.True(orders[0].CreatedAt >= orders[1].CreatedAt);
        Assert.True(orders[1].CreatedAt >= orders[2].CreatedAt);
    }

    [Fact]
    public async Task ListAsync_Should_Paginate_Correctly()
    {
        using var db = CreateDbContext();
        var repo = CreateRepository(db);

        for (int i = 0; i < 25; i++)
        {
            await repo.CreateAsync(new Order { CustomerId = $"cust-{i}", Items = [ new OrderItem { ProductId = "p", ProductName = "Item", Quantity = 1, UnitPrice = 1, TotalPrice = 1 } ] });
        }

        var (page1, total1) = await repo.ListAsync(pageSize: 10, pageNumber: 1, statusFilter: null);
        var (page2, total2) = await repo.ListAsync(pageSize: 10, pageNumber: 2, statusFilter: null);
        var (page3, total3) = await repo.ListAsync(pageSize: 10, pageNumber: 3, statusFilter: null);

        Assert.Equal(25, total1);
        Assert.Equal(25, total2);
        Assert.Equal(25, total3);
        Assert.Equal(10, page1.Count);
        Assert.Equal(10, page2.Count);
        Assert.Equal(5, page3.Count);
    }
}
