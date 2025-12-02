using Grpc.Core;
using GrpcContracts.Orders;
using GrpcServer.Repositories;

namespace GrpcServer.Services;

public class OrderServiceImpl : OrderService.OrderServiceBase
{
    private readonly IOrderRepository _repository;
    private readonly ICustomerRepository _customerRepository;
    private readonly ILogger<OrderServiceImpl> _logger;

    public OrderServiceImpl(
        IOrderRepository repository, 
        ICustomerRepository customerRepository,
        ILogger<OrderServiceImpl> logger)
    {
        _repository = repository;
        _customerRepository = customerRepository;
        _logger = logger;
    }

    public override async Task<OrderResponse> GetOrder(GetOrderRequest request, ServerCallContext context)
    {
        try
        {
            _logger.LogInformation("Getting order with ID: {OrderId}", request.Id);

            if (string.IsNullOrWhiteSpace(request.Id))
            {
                return new OrderResponse
                {
                    Success = false,
                    Message = "Order ID is required"
                };
            }

            var order = await _repository.GetByIdAsync(request.Id);

            if (order == null)
            {
                return new OrderResponse
                {
                    Success = false,
                    Message = $"Order with ID {request.Id} not found"
                };
            }

            return new OrderResponse
            {
                Success = true,
                Message = "Order retrieved successfully",
                Order = MapToProtoOrder(order)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting order with ID: {OrderId}", request.Id);
            throw new RpcException(new Status(StatusCode.Internal, "An error occurred while retrieving the order"));
        }
    }

    public override async Task<OrderResponse> CreateOrder(CreateOrderRequest request, ServerCallContext context)
    {
        try
        {
            _logger.LogInformation("Creating order for customer: {CustomerId}", request.CustomerId);

            if (string.IsNullOrWhiteSpace(request.CustomerId))
            {
                return new OrderResponse
                {
                    Success = false,
                    Message = "Customer ID is required"
                };
            }

            // Verify customer exists
            var customer = await _customerRepository.GetByIdAsync(request.CustomerId);
            if (customer == null)
            {
                return new OrderResponse
                {
                    Success = false,
                    Message = $"Customer with ID {request.CustomerId} not found"
                };
            }

            if (request.Items.Count == 0)
            {
                return new OrderResponse
                {
                    Success = false,
                    Message = "Order must contain at least one item"
                };
            }

            var order = new Models.Order
            {
                CustomerId = request.CustomerId,
                Notes = request.Notes,
                Items = request.Items.Select(i => new Models.OrderItem
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    TotalPrice = i.Quantity * i.UnitPrice
                }).ToList()
            };

            var created = await _repository.CreateAsync(order);

            return new OrderResponse
            {
                Success = true,
                Message = "Order created successfully",
                Order = MapToProtoOrder(created)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order");
            throw new RpcException(new Status(StatusCode.Internal, "An error occurred while creating the order"));
        }
    }

    public override async Task<OrderResponse> UpdateOrderStatus(UpdateOrderStatusRequest request, ServerCallContext context)
    {
        try
        {
            _logger.LogInformation("Updating order status - ID: {OrderId}, Status: {Status}", 
                request.Id, request.Status);

            if (string.IsNullOrWhiteSpace(request.Id))
            {
                return new OrderResponse
                {
                    Success = false,
                    Message = "Order ID is required"
                };
            }

            var order = await _repository.GetByIdAsync(request.Id);
            if (order == null)
            {
                return new OrderResponse
                {
                    Success = false,
                    Message = $"Order with ID {request.Id} not found"
                };
            }

            // Validate status transition
            if (!IsValidStatusTransition(order.Status, MapToModelOrderStatus(request.Status)))
            {
                return new OrderResponse
                {
                    Success = false,
                    Message = $"Invalid status transition from {order.Status} to {request.Status}"
                };
            }

            order.Status = MapToModelOrderStatus(request.Status);
            var updated = await _repository.UpdateAsync(order);

            return new OrderResponse
            {
                Success = true,
                Message = "Order status updated successfully",
                Order = MapToProtoOrder(updated!)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating order status");
            throw new RpcException(new Status(StatusCode.Internal, "An error occurred while updating the order status"));
        }
    }

    public override async Task<OrderResponse> CancelOrder(CancelOrderRequest request, ServerCallContext context)
    {
        try
        {
            _logger.LogInformation("Cancelling order with ID: {OrderId}, Reason: {Reason}", 
                request.Id, request.Reason);

            if (string.IsNullOrWhiteSpace(request.Id))
            {
                return new OrderResponse
                {
                    Success = false,
                    Message = "Order ID is required"
                };
            }

            var order = await _repository.GetByIdAsync(request.Id);
            if (order == null)
            {
                return new OrderResponse
                {
                    Success = false,
                    Message = $"Order with ID {request.Id} not found"
                };
            }

            if (order.Status == Models.OrderStatus.Delivered || order.Status == Models.OrderStatus.Cancelled)
            {
                return new OrderResponse
                {
                    Success = false,
                    Message = $"Cannot cancel order with status {order.Status}"
                };
            }

            order.Status = Models.OrderStatus.Cancelled;
            order.Notes += $"\nCancellation Reason: {request.Reason}";
            var updated = await _repository.UpdateAsync(order);

            return new OrderResponse
            {
                Success = true,
                Message = "Order cancelled successfully",
                Order = MapToProtoOrder(updated!)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling order");
            throw new RpcException(new Status(StatusCode.Internal, "An error occurred while cancelling the order"));
        }
    }

    public override async Task<ListOrdersResponse> ListOrdersByCustomer(
        ListOrdersByCustomerRequest request, ServerCallContext context)
    {
        try
        {
            _logger.LogInformation("Listing orders for customer: {CustomerId}", request.CustomerId);

            if (string.IsNullOrWhiteSpace(request.CustomerId))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Customer ID is required"));
            }

            var pageSize = request.PageSize > 0 ? request.PageSize : 10;
            var pageNumber = request.PageNumber > 0 ? request.PageNumber : 1;

            var (orders, totalCount) = await _repository.ListByCustomerAsync(
                request.CustomerId, pageSize, pageNumber);

            var response = new ListOrdersResponse
            {
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            response.Orders.AddRange(orders.Select(MapToProtoOrder));

            return response;
        }
        catch (Exception ex) when (ex is not RpcException)
        {
            _logger.LogError(ex, "Error listing orders by customer");
            throw new RpcException(new Status(StatusCode.Internal, "An error occurred while listing orders"));
        }
    }

    public override async Task<ListOrdersResponse> ListOrders(ListOrdersRequest request, ServerCallContext context)
    {
        try
        {
            _logger.LogInformation("Listing orders - Page: {PageNumber}, Size: {PageSize}, Status: {Status}", 
                request.PageNumber, request.PageSize, request.StatusFilter);

            var pageSize = request.PageSize > 0 ? request.PageSize : 10;
            var pageNumber = request.PageNumber > 0 ? request.PageNumber : 1;
            var statusFilter = request.StatusFilter != OrderStatus.Unspecified 
                ? MapToModelOrderStatus(request.StatusFilter) 
                : (Models.OrderStatus?)null;

            var (orders, totalCount) = await _repository.ListAsync(pageSize, pageNumber, statusFilter);

            var response = new ListOrdersResponse
            {
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            response.Orders.AddRange(orders.Select(MapToProtoOrder));

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error listing orders");
            throw new RpcException(new Status(StatusCode.Internal, "An error occurred while listing orders"));
        }
    }

    private static Order MapToProtoOrder(Models.Order order)
    {
        var protoOrder = new Order
        {
            Id = order.Id,
            CustomerId = order.CustomerId,
            Status = MapToProtoOrderStatus(order.Status),
            TotalAmount = order.TotalAmount,
            CreatedAt = order.CreatedAt,
            UpdatedAt = order.UpdatedAt,
            Notes = order.Notes
        };

        protoOrder.Items.AddRange(order.Items.Select(i => new OrderItem
        {
            ProductId = i.ProductId,
            ProductName = i.ProductName,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            TotalPrice = i.TotalPrice
        }));

        return protoOrder;
    }

    private static OrderStatus MapToProtoOrderStatus(Models.OrderStatus status)
    {
        return status switch
        {
            Models.OrderStatus.Pending => OrderStatus.Pending,
            Models.OrderStatus.Confirmed => OrderStatus.Confirmed,
            Models.OrderStatus.Processing => OrderStatus.Processing,
            Models.OrderStatus.Shipped => OrderStatus.Shipped,
            Models.OrderStatus.Delivered => OrderStatus.Delivered,
            Models.OrderStatus.Cancelled => OrderStatus.Cancelled,
            _ => OrderStatus.Unspecified
        };
    }

    private static Models.OrderStatus MapToModelOrderStatus(OrderStatus status)
    {
        return status switch
        {
            OrderStatus.Pending => Models.OrderStatus.Pending,
            OrderStatus.Confirmed => Models.OrderStatus.Confirmed,
            OrderStatus.Processing => Models.OrderStatus.Processing,
            OrderStatus.Shipped => Models.OrderStatus.Shipped,
            OrderStatus.Delivered => Models.OrderStatus.Delivered,
            OrderStatus.Cancelled => Models.OrderStatus.Cancelled,
            _ => Models.OrderStatus.Unspecified
        };
    }

    private static bool IsValidStatusTransition(Models.OrderStatus current, Models.OrderStatus next)
    {
        // Define valid status transitions
        return (current, next) switch
        {
            (Models.OrderStatus.Pending, Models.OrderStatus.Confirmed) => true,
            (Models.OrderStatus.Confirmed, Models.OrderStatus.Processing) => true,
            (Models.OrderStatus.Processing, Models.OrderStatus.Shipped) => true,
            (Models.OrderStatus.Shipped, Models.OrderStatus.Delivered) => true,
            _ => false
        };
    }
}
