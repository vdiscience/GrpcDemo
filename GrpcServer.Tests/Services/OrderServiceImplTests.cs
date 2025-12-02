using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Grpc.Core;
using GrpcContracts.Orders;
using GrpcServer.Models;
using GrpcServer.Repositories;
using GrpcServer.Services;
using GrpcServer.Tests.Helpers;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace GrpcServer.Tests.Services;

public class OrderServiceImplTests
{
    private readonly Mock<IOrderRepository> _orderRepoMock;
    private readonly Mock<ICustomerRepository> _customerRepoMock;
    private readonly Mock<ILogger<OrderServiceImpl>> _loggerMock;
    private readonly OrderServiceImpl _service;
    private readonly ServerCallContext _context;

    public OrderServiceImplTests()
    {
        _orderRepoMock = new Mock<IOrderRepository>();
        _customerRepoMock = new Mock<ICustomerRepository>();
        _loggerMock = new Mock<ILogger<OrderServiceImpl>>();
        _service = new OrderServiceImpl(_orderRepoMock.Object, _customerRepoMock.Object, _loggerMock.Object);
        _context = TestServerCallContext.Create();
    }

    [Fact]
    public async Task GetOrder_Should_Return_Success_When_Order_Exists()
    {
        var orderId = "order-123";
        var order = new Models.Order
        {
            Id = orderId,
            CustomerId = "cust-1",
            Status = Models.OrderStatus.Pending,
            TotalAmount = 100,
            Items = [
                new Models.OrderItem { Id = "item-1", ProductId = "p1", ProductName = "Product 1", Quantity = 2, UnitPrice = 50, TotalPrice = 100 }
            ],
            CreatedAt = 1000,
            UpdatedAt = 1000
        };

        _orderRepoMock.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);

        var request = new GetOrderRequest { Id = orderId };
        var response = await _service.GetOrder(request, _context);

        Assert.True(response.Success);
        Assert.Equal("Order retrieved successfully", response.Message);
        Assert.NotNull(response.Order);
        Assert.Equal(orderId, response.Order.Id);
        Assert.Single(response.Order.Items);
        Assert.Equal(100, response.Order.TotalAmount);
    }

    [Fact]
    public async Task GetOrder_Should_Return_Failure_When_Id_Is_Empty()
    {
        var request = new GetOrderRequest { Id = "" };
        var response = await _service.GetOrder(request, _context);

        Assert.False(response.Success);
        Assert.Equal("Order ID is required", response.Message);
        Assert.Null(response.Order);
    }

    [Fact]
    public async Task GetOrder_Should_Return_Failure_When_Order_Not_Found()
    {
        var orderId = "non-existent";
        _orderRepoMock.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync((Models.Order?)null);

        var request = new GetOrderRequest { Id = orderId };
        var response = await _service.GetOrder(request, _context);

        Assert.False(response.Success);
        Assert.Contains("not found", response.Message);
        Assert.Null(response.Order);
    }

    [Fact]
    public async Task GetOrder_Should_Throw_RpcException_On_Repository_Error()
    {
        var orderId = "order-123";
        _orderRepoMock.Setup(r => r.GetByIdAsync(orderId)).ThrowsAsync(new Exception("Database error"));

        var request = new GetOrderRequest { Id = orderId };

        await Assert.ThrowsAsync<RpcException>(() => _service.GetOrder(request, _context));
    }

    [Fact]
    public async Task CreateOrder_Should_Create_Order_Successfully()
    {
        var customerId = "cust-1";
        var customer = new Models.Customer { Id = customerId, Email = "test@test.com", FirstName = "Test", LastName = "User" };
        
        _customerRepoMock.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync(customer);
        
        var createdOrder = new Models.Order
        {
            Id = "order-new",
            CustomerId = customerId,
            Status = Models.OrderStatus.Pending,
            Items = [
                new Models.OrderItem { Id = "item-1", ProductId = "p1", ProductName = "Product 1", Quantity = 2, UnitPrice = 25, TotalPrice = 50 }
            ],
            TotalAmount = 50,
            CreatedAt = 2000,
            UpdatedAt = 2000
        };

        _orderRepoMock.Setup(r => r.CreateAsync(It.IsAny<Models.Order>())).ReturnsAsync(createdOrder);

        var request = new CreateOrderRequest
        {
            CustomerId = customerId,
            Notes = "Test order"
        };
        request.Items.Add(new GrpcContracts.Orders.OrderItem
        {
            ProductId = "p1",
            ProductName = "Product 1",
            Quantity = 2,
            UnitPrice = 25,
            TotalPrice = 50
        });

        var response = await _service.CreateOrder(request, _context);

        Assert.True(response.Success);
        Assert.Equal("Order created successfully", response.Message);
        Assert.NotNull(response.Order);
        Assert.Equal("order-new", response.Order.Id);
        Assert.Single(response.Order.Items);
    }

    [Fact]
    public async Task CreateOrder_Should_Return_Failure_When_Customer_Id_Is_Empty()
    {
        var request = new CreateOrderRequest { CustomerId = "" };
        request.Items.Add(new GrpcContracts.Orders.OrderItem { ProductId = "p1", ProductName = "Product", Quantity = 1, UnitPrice = 10 });

        var response = await _service.CreateOrder(request, _context);

        Assert.False(response.Success);
        Assert.Equal("Customer ID is required", response.Message);
    }

    [Fact]
    public async Task CreateOrder_Should_Return_Failure_When_Customer_Not_Found()
    {
        var customerId = "non-existent";
        _customerRepoMock.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync((Models.Customer?)null);

        var request = new CreateOrderRequest { CustomerId = customerId };
        request.Items.Add(new GrpcContracts.Orders.OrderItem { ProductId = "p1", ProductName = "Product", Quantity = 1, UnitPrice = 10 });

        var response = await _service.CreateOrder(request, _context);

        Assert.False(response.Success);
        Assert.Contains("Customer with ID", response.Message);
        Assert.Contains("not found", response.Message);
    }

    [Fact]
    public async Task CreateOrder_Should_Return_Failure_When_No_Items()
    {
        var customerId = "cust-1";
        var customer = new Models.Customer { Id = customerId, Email = "test@test.com" };
        _customerRepoMock.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync(customer);

        var request = new CreateOrderRequest { CustomerId = customerId };

        var response = await _service.CreateOrder(request, _context);

        Assert.False(response.Success);
        Assert.Equal("Order must contain at least one item", response.Message);
    }

    [Fact]
    public async Task UpdateOrderStatus_Should_Update_Status_Successfully()
    {
        var orderId = "order-123";
        var order = new Models.Order
        {
            Id = orderId,
            CustomerId = "cust-1",
            Status = Models.OrderStatus.Pending,
            Items = [new Models.OrderItem { ProductId = "p1", ProductName = "Product", Quantity = 1, UnitPrice = 10, TotalPrice = 10 }],
            TotalAmount = 10,
            CreatedAt = 1000,
            UpdatedAt = 1000
        };

        _orderRepoMock.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        
        var updatedOrder = new Models.Order
        {
            Id = orderId,
            CustomerId = "cust-1",
            Status = Models.OrderStatus.Confirmed,
            Items = order.Items,
            TotalAmount = 10,
            CreatedAt = 1000,
            UpdatedAt = 2000
        };

        _orderRepoMock.Setup(r => r.UpdateAsync(It.IsAny<Models.Order>())).ReturnsAsync(updatedOrder);

        var request = new UpdateOrderStatusRequest
        {
            Id = orderId,
            Status = GrpcContracts.Orders.OrderStatus.Confirmed
        };

        var response = await _service.UpdateOrderStatus(request, _context);

        Assert.True(response.Success);
        Assert.Equal("Order status updated successfully", response.Message);
        Assert.Equal(GrpcContracts.Orders.OrderStatus.Confirmed, response.Order.Status);
    }

    [Fact]
    public async Task UpdateOrderStatus_Should_Return_Failure_For_Invalid_Transition()
    {
        var orderId = "order-123";
        var order = new Models.Order
        {
            Id = orderId,
            CustomerId = "cust-1",
            Status = Models.OrderStatus.Pending,
            Items = [new Models.OrderItem { ProductId = "p1", ProductName = "Product", Quantity = 1, UnitPrice = 10, TotalPrice = 10 }],
            TotalAmount = 10
        };

        _orderRepoMock.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);

        var request = new UpdateOrderStatusRequest
        {
            Id = orderId,
            Status = GrpcContracts.Orders.OrderStatus.Delivered
        };

        var response = await _service.UpdateOrderStatus(request, _context);

        Assert.False(response.Success);
        Assert.Contains("Invalid status transition", response.Message);
    }

    [Fact]
    public async Task UpdateOrderStatus_Should_Return_Failure_When_Order_Not_Found()
    {
        var orderId = "non-existent";
        _orderRepoMock.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync((Models.Order?)null);

        var request = new UpdateOrderStatusRequest
        {
            Id = orderId,
            Status = GrpcContracts.Orders.OrderStatus.Confirmed
        };

        var response = await _service.UpdateOrderStatus(request, _context);

        Assert.False(response.Success);
        Assert.Contains("not found", response.Message);
    }

    [Fact]
    public async Task CancelOrder_Should_Cancel_Order_Successfully()
    {
        var orderId = "order-123";
        var order = new Models.Order
        {
            Id = orderId,
            CustomerId = "cust-1",
            Status = Models.OrderStatus.Pending,
            Items = [new Models.OrderItem { ProductId = "p1", ProductName = "Product", Quantity = 1, UnitPrice = 10, TotalPrice = 10 }],
            TotalAmount = 10,
            Notes = "Original note"
        };

        _orderRepoMock.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);

        var cancelledOrder = new Models.Order
        {
            Id = orderId,
            CustomerId = "cust-1",
            Status = Models.OrderStatus.Cancelled,
            Items = order.Items,
            TotalAmount = 10,
            Notes = order.Notes + "\nCancellation Reason: Customer request"
        };

        _orderRepoMock.Setup(r => r.UpdateAsync(It.IsAny<Models.Order>())).ReturnsAsync(cancelledOrder);

        var request = new CancelOrderRequest
        {
            Id = orderId,
            Reason = "Customer request"
        };

        var response = await _service.CancelOrder(request, _context);

        Assert.True(response.Success);
        Assert.Equal("Order cancelled successfully", response.Message);
        Assert.Equal(GrpcContracts.Orders.OrderStatus.Cancelled, response.Order.Status);
        Assert.Contains("Customer request", response.Order.Notes);
    }

    [Fact]
    public async Task CancelOrder_Should_Return_Failure_When_Already_Delivered()
    {
        var orderId = "order-123";
        var order = new Models.Order
        {
            Id = orderId,
            CustomerId = "cust-1",
            Status = Models.OrderStatus.Delivered,
            Items = [new Models.OrderItem { ProductId = "p1", ProductName = "Product", Quantity = 1, UnitPrice = 10, TotalPrice = 10 }],
            TotalAmount = 10
        };

        _orderRepoMock.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);

        var request = new CancelOrderRequest
        {
            Id = orderId,
            Reason = "Changed mind"
        };

        var response = await _service.CancelOrder(request, _context);

        Assert.False(response.Success);
        Assert.Contains("Cannot cancel order", response.Message);
    }

    [Fact]
    public async Task CancelOrder_Should_Return_Failure_When_Already_Cancelled()
    {
        var orderId = "order-123";
        var order = new Models.Order
        {
            Id = orderId,
            CustomerId = "cust-1",
            Status = Models.OrderStatus.Cancelled,
            Items = [new Models.OrderItem { ProductId = "p1", ProductName = "Product", Quantity = 1, UnitPrice = 10, TotalPrice = 10 }],
            TotalAmount = 10
        };

        _orderRepoMock.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);

        var request = new CancelOrderRequest
        {
            Id = orderId,
            Reason = "Duplicate cancellation"
        };

        var response = await _service.CancelOrder(request, _context);

        Assert.False(response.Success);
        Assert.Contains("Cannot cancel order", response.Message);
    }

    [Fact]
    public async Task ListOrdersByCustomer_Should_Return_Paginated_Orders()
    {
        var customerId = "cust-1";
        var orders = new List<Models.Order>
        {
            new() { Id = "o1", CustomerId = customerId, Status = Models.OrderStatus.Pending, TotalAmount = 100, Items = [] },
            new() { Id = "o2", CustomerId = customerId, Status = Models.OrderStatus.Confirmed, TotalAmount = 200, Items = [] }
        };

        _orderRepoMock.Setup(r => r.ListByCustomerAsync(customerId, 10, 1))
            .ReturnsAsync((orders, 15));

        var request = new ListOrdersByCustomerRequest
        {
            CustomerId = customerId,
            PageSize = 10,
            PageNumber = 1
        };

        var response = await _service.ListOrdersByCustomer(request, _context);

        Assert.Equal(15, response.TotalCount);
        Assert.Equal(2, response.Orders.Count);
        Assert.Equal(1, response.PageNumber);
        Assert.Equal(10, response.PageSize);
    }

    [Fact]
    public async Task ListOrdersByCustomer_Should_Use_Default_Page_Size_When_Zero()
    {
        var customerId = "cust-1";
        _orderRepoMock.Setup(r => r.ListByCustomerAsync(customerId, 10, 1))
            .ReturnsAsync((new List<Models.Order>(), 0));

        var request = new ListOrdersByCustomerRequest
        {
            CustomerId = customerId,
            PageSize = 0,
            PageNumber = 0
        };

        var response = await _service.ListOrdersByCustomer(request, _context);

        Assert.Equal(10, response.PageSize);
        Assert.Equal(1, response.PageNumber);
    }

    [Fact]
    public async Task ListOrdersByCustomer_Should_Throw_RpcException_When_CustomerId_Empty()
    {
        var request = new ListOrdersByCustomerRequest
        {
            CustomerId = "",
            PageSize = 10,
            PageNumber = 1
        };

        await Assert.ThrowsAsync<RpcException>(() => _service.ListOrdersByCustomer(request, _context));
    }

    [Fact]
    public async Task ListOrders_Should_Return_All_Orders_When_No_Status_Filter()
    {
        var orders = new List<Models.Order>
        {
            new() { Id = "o1", CustomerId = "c1", Status = Models.OrderStatus.Pending, TotalAmount = 100, Items = [] },
            new() { Id = "o2", CustomerId = "c2", Status = Models.OrderStatus.Confirmed, TotalAmount = 200, Items = [] },
            new() { Id = "o3", CustomerId = "c3", Status = Models.OrderStatus.Processing, TotalAmount = 300, Items = [] }
        };

        _orderRepoMock.Setup(r => r.ListAsync(10, 1, null))
            .ReturnsAsync((orders, 3));

        var request = new ListOrdersRequest
        {
            PageSize = 10,
            PageNumber = 1,
            StatusFilter = GrpcContracts.Orders.OrderStatus.Unspecified
        };

        var response = await _service.ListOrders(request, _context);

        Assert.Equal(3, response.TotalCount);
        Assert.Equal(3, response.Orders.Count);
    }

    [Fact]
    public async Task ListOrders_Should_Filter_By_Status()
    {
        var orders = new List<Models.Order>
        {
            new() { Id = "o1", CustomerId = "c1", Status = Models.OrderStatus.Confirmed, TotalAmount = 100, Items = [] }
        };

        _orderRepoMock.Setup(r => r.ListAsync(10, 1, Models.OrderStatus.Confirmed))
            .ReturnsAsync((orders, 1));

        var request = new ListOrdersRequest
        {
            PageSize = 10,
            PageNumber = 1,
            StatusFilter = GrpcContracts.Orders.OrderStatus.Confirmed
        };

        var response = await _service.ListOrders(request, _context);

        Assert.Equal(1, response.TotalCount);
        Assert.Single(response.Orders);
        Assert.All(response.Orders, o => Assert.Equal(GrpcContracts.Orders.OrderStatus.Confirmed, o.Status));
    }
}
