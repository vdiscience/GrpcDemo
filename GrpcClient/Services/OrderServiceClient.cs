using Grpc.Core;
using Grpc.Net.Client;
using GrpcContracts.Orders;
using Microsoft.Extensions.Logging;

namespace GrpcClient.Services;

public class OrderServiceClient
{
    private readonly OrderService.OrderServiceClient _client;
    private readonly ILogger<OrderServiceClient> _logger;

    public OrderServiceClient(GrpcChannel channel, ILogger<OrderServiceClient> logger)
    {
        _client = new OrderService.OrderServiceClient(channel);
        _logger = logger;
    }

    public async Task<Order?> CreateOrderAsync(
        string customerId, 
        IEnumerable<(string productId, string productName, int quantity, double unitPrice)> items,
        string notes = "")
    {
        try
        {
            var request = new CreateOrderRequest
            {
                CustomerId = customerId,
                Notes = notes
            };

            foreach (var (productId, productName, quantity, unitPrice) in items)
            {
                request.Items.Add(new OrderItem
                {
                    ProductId = productId,
                    ProductName = productName,
                    Quantity = quantity,
                    UnitPrice = unitPrice,
                    TotalPrice = quantity * unitPrice
                });
            }

            var response = await _client.CreateOrderAsync(request);

            if (response.Success)
            {
                _logger.LogInformation("Order created successfully: {OrderId}", response.Order.Id);
                return response.Order;
            }
            else
            {
                _logger.LogWarning("Failed to create order: {Message}", response.Message);
                return null;
            }
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "RPC error creating order");
            return null;
        }
    }

    public async Task<Order?> GetOrderAsync(string id)
    {
        try
        {
            var request = new GetOrderRequest { Id = id };
            var response = await _client.GetOrderAsync(request);

            if (response.Success)
            {
                _logger.LogInformation("Order retrieved successfully: {OrderId}", id);
                return response.Order;
            }
            else
            {
                _logger.LogWarning("Failed to get order: {Message}", response.Message);
                return null;
            }
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "RPC error getting order");
            return null;
        }
    }

    public async Task<Order?> UpdateOrderStatusAsync(string id, OrderStatus status)
    {
        try
        {
            var request = new UpdateOrderStatusRequest
            {
                Id = id,
                Status = status
            };

            var response = await _client.UpdateOrderStatusAsync(request);

            if (response.Success)
            {
                _logger.LogInformation("Order status updated successfully: {OrderId} -> {Status}", id, status);
                return response.Order;
            }
            else
            {
                _logger.LogWarning("Failed to update order status: {Message}", response.Message);
                return null;
            }
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "RPC error updating order status");
            return null;
        }
    }

    public async Task<Order?> CancelOrderAsync(string id, string reason)
    {
        try
        {
            var request = new CancelOrderRequest
            {
                Id = id,
                Reason = reason
            };

            var response = await _client.CancelOrderAsync(request);

            if (response.Success)
            {
                _logger.LogInformation("Order cancelled successfully: {OrderId}", id);
                return response.Order;
            }
            else
            {
                _logger.LogWarning("Failed to cancel order: {Message}", response.Message);
                return null;
            }
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "RPC error cancelling order");
            return null;
        }
    }

    public async Task<ListOrdersResponse?> ListOrdersByCustomerAsync(
        string customerId, 
        int pageSize = 10, 
        int pageNumber = 1)
    {
        try
        {
            var request = new ListOrdersByCustomerRequest
            {
                CustomerId = customerId,
                PageSize = pageSize,
                PageNumber = pageNumber
            };

            var response = await _client.ListOrdersByCustomerAsync(request);

            _logger.LogInformation("Retrieved {Count} orders for customer {CustomerId}", 
                response.Orders.Count, customerId);

            Console.WriteLine($"Total orders for customer: {response.TotalCount}");
            foreach (var order in response.Orders)
            {
                Console.WriteLine($"  - Order {order.Id}: ${order.TotalAmount:F2} - Status: {order.Status}");
            }

            return response;
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "RPC error listing orders by customer");
            return null;
        }
    }

    public async Task<ListOrdersResponse?> ListOrdersAsync(
        int pageSize = 10, 
        int pageNumber = 1, 
        OrderStatus? statusFilter = null)
    {
        try
        {
            var request = new ListOrdersRequest
            {
                PageSize = pageSize,
                PageNumber = pageNumber,
                StatusFilter = statusFilter ?? OrderStatus.Unspecified
            };

            var response = await _client.ListOrdersAsync(request);

            _logger.LogInformation("Retrieved {Count} orders (Page {PageNumber})", 
                response.Orders.Count, response.PageNumber);

            Console.WriteLine($"Total orders: {response.TotalCount}");
            foreach (var order in response.Orders)
            {
                Console.WriteLine($"  - Order {order.Id}: Customer {order.CustomerId}, ${order.TotalAmount:F2} - Status: {order.Status}");
            }

            return response;
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "RPC error listing orders");
            return null;
        }
    }
}
