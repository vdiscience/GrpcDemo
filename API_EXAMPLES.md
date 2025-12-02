# API Examples

This document provides example API calls for testing the gRPC services.

## Using the Client Application

The easiest way to test is to run the client application:

```bash
cd GrpcClient
dotnet run
```

## Using grpcurl

Install grpcurl: https://github.com/fullstorydev/grpcurl

### List Services

```bash
grpcurl -plaintext localhost:5001 list
```

Output:
```
customers.CustomerService
grpc.reflection.v1alpha.ServerReflection
orders.OrderService
```

### List Methods

```bash
grpcurl -plaintext localhost:5001 list customers.CustomerService
```

## Customer Service Examples

### CreateCustomer

```bash
grpcurl -plaintext -d '{
  "first_name": "John",
  "last_name": "Doe",
  "email": "john.doe@example.com",
  "phone": "+1234567890",
  "address": {
    "street": "123 Main St",
    "city": "New York",
    "state": "NY",
    "postal_code": "10001",
    "country": "USA"
  }
}' localhost:5001 customers.CustomerService/CreateCustomer
```

### GetCustomer

```bash
grpcurl -plaintext -d '{
  "id": "YOUR_CUSTOMER_ID"
}' localhost:5001 customers.CustomerService/GetCustomer
```

### UpdateCustomer

```bash
grpcurl -plaintext -d '{
  "id": "YOUR_CUSTOMER_ID",
  "first_name": "John",
  "last_name": "Doe Jr.",
  "email": "john.doe.jr@example.com",
  "phone": "+1234567890",
  "address": {
    "street": "123 Main St",
    "city": "New York",
    "state": "NY",
    "postal_code": "10001",
    "country": "USA"
  }
}' localhost:5001 customers.CustomerService/UpdateCustomer
```

### DeleteCustomer

```bash
grpcurl -plaintext -d '{
  "id": "YOUR_CUSTOMER_ID"
}' localhost:5001 customers.CustomerService/DeleteCustomer
```

### ListCustomers

```bash
grpcurl -plaintext -d '{
  "page_size": 10,
  "page_number": 1
}' localhost:5001 customers.CustomerService/ListCustomers
```

### StreamCustomers

```bash
grpcurl -plaintext -d '{}' localhost:5001 customers.CustomerService/StreamCustomers
```

## Order Service Examples

### CreateOrder

```bash
grpcurl -plaintext -d '{
  "customer_id": "YOUR_CUSTOMER_ID",
  "items": [
    {
      "product_id": "prod-1",
      "product_name": "Laptop",
      "quantity": 1,
      "unit_price": 999.99,
      "total_price": 999.99
    },
    {
      "product_id": "prod-2",
      "product_name": "Mouse",
      "quantity": 2,
      "unit_price": 29.99,
      "total_price": 59.98
    }
  ],
  "notes": "Please handle with care"
}' localhost:5001 orders.OrderService/CreateOrder
```

### GetOrder

```bash
grpcurl -plaintext -d '{
  "id": "YOUR_ORDER_ID"
}' localhost:5001 orders.OrderService/GetOrder
```

### UpdateOrderStatus

```bash
grpcurl -plaintext -d '{
  "id": "YOUR_ORDER_ID",
  "status": "ORDER_STATUS_CONFIRMED"
}' localhost:5001 orders.OrderService/UpdateOrderStatus
```

Valid statuses:
- `ORDER_STATUS_PENDING`
- `ORDER_STATUS_CONFIRMED`
- `ORDER_STATUS_PROCESSING`
- `ORDER_STATUS_SHIPPED`
- `ORDER_STATUS_DELIVERED`
- `ORDER_STATUS_CANCELLED`

### CancelOrder

```bash
grpcurl -plaintext -d '{
  "id": "YOUR_ORDER_ID",
  "reason": "Customer changed mind"
}' localhost:5001 orders.OrderService/CancelOrder
```

### ListOrdersByCustomer

```bash
grpcurl -plaintext -d '{
  "customer_id": "YOUR_CUSTOMER_ID",
  "page_size": 10,
  "page_number": 1
}' localhost:5001 orders.OrderService/ListOrdersByCustomer
```

### ListOrders

```bash
grpcurl -plaintext -d '{
  "page_size": 10,
  "page_number": 1,
  "status_filter": "ORDER_STATUS_PENDING"
}' localhost:5001 orders.OrderService/ListOrders
```

## Using Postman

Postman supports gRPC calls:

1. Create a new gRPC request
2. Enter server URL: `localhost:5001`
3. Import proto files from `GrpcContracts/Protos/`
4. Select service and method
5. Fill in the request message
6. Click Invoke

## C# Code Examples

### Basic Customer Creation

```csharp
using Grpc.Net.Client;
using GrpcContracts.Customers;

var channel = GrpcChannel.ForAddress("http://localhost:5001");
var client = new CustomerService.CustomerServiceClient(channel);

var request = new CreateCustomerRequest
{
    FirstName = "John",
    LastName = "Doe",
    Email = "john.doe@example.com",
    Phone = "+1234567890",
    Address = new Address
    {
        Street = "123 Main St",
        City = "New York",
        State = "NY",
        PostalCode = "10001",
        Country = "USA"
    }
};

var response = await client.CreateCustomerAsync(request);

if (response.Success)
{
    Console.WriteLine($"Customer created with ID: {response.Customer.Id}");
}
```

### Basic Order Creation

```csharp
using Grpc.Net.Client;
using GrpcContracts.Orders;

var channel = GrpcChannel.ForAddress("http://localhost:5001");
var client = new OrderService.OrderServiceClient(channel);

var request = new CreateOrderRequest
{
    CustomerId = "your-customer-id",
    Notes = "Please handle with care"
};

request.Items.Add(new OrderItem
{
    ProductId = "prod-1",
    ProductName = "Laptop",
    Quantity = 1,
    UnitPrice = 999.99,
    TotalPrice = 999.99
});

var response = await client.CreateOrderAsync(request);

if (response.Success)
{
    Console.WriteLine($"Order created with ID: {response.Order.Id}");
    Console.WriteLine($"Total: ${response.Order.TotalAmount}");
}
```

### Streaming Example

```csharp
using Grpc.Net.Client;
using GrpcContracts.Customers;

var channel = GrpcChannel.ForAddress("http://localhost:5001");
var client = new CustomerService.CustomerServiceClient(channel);

var request = new StreamCustomersRequest();
using var call = client.StreamCustomers(request);

await foreach (var response in call.ResponseStream.ReadAllAsync())
{
    if (response.Success && response.Customer != null)
    {
        Console.WriteLine($"Received: {response.Customer.FirstName} {response.Customer.LastName}");
    }
}
```

### With Deadline/Timeout

```csharp
var deadline = DateTime.UtcNow.AddSeconds(30);
var response = await client.GetCustomerAsync(
    new GetCustomerRequest { Id = "customer-id" },
    deadline: deadline
);
```

### With Metadata (Headers)

```csharp
var headers = new Metadata
{
    { "authorization", "Bearer YOUR_TOKEN" },
    { "x-request-id", Guid.NewGuid().ToString() }
};

var response = await client.GetCustomerAsync(
    new GetCustomerRequest { Id = "customer-id" },
    headers: headers
);
```

### Error Handling

```csharp
try
{
    var response = await client.GetCustomerAsync(
        new GetCustomerRequest { Id = "invalid-id" }
    );
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
{
    Console.WriteLine("Customer not found");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine($"Invalid argument: {ex.Status.Detail}");
}
catch (RpcException ex)
{
    Console.WriteLine($"RPC Error: {ex.Status}");
}
```

## Integration Testing Example

```csharp
using Grpc.Net.Client;
using Xunit;

public class CustomerServiceIntegrationTests : IDisposable
{
    private readonly GrpcChannel _channel;
    private readonly CustomerService.CustomerServiceClient _client;

    public CustomerServiceIntegrationTests()
    {
        _channel = GrpcChannel.ForAddress("http://localhost:5001");
        _client = new CustomerService.CustomerServiceClient(_channel);
    }

    [Fact]
    public async Task CreateAndGetCustomer_Success()
    {
        // Create
        var createRequest = new CreateCustomerRequest
        {
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com",
            Phone = "+1234567890"
        };

        var createResponse = await _client.CreateCustomerAsync(createRequest);
        Assert.True(createResponse.Success);
        
        var customerId = createResponse.Customer.Id;

        // Get
        var getRequest = new GetCustomerRequest { Id = customerId };
        var getResponse = await _client.GetCustomerAsync(getRequest);
        
        Assert.True(getResponse.Success);
        Assert.Equal("Test", getResponse.Customer.FirstName);
    }

    public void Dispose()
    {
        _channel.Dispose();
    }
}
```

## Load Testing with ghz

Install ghz: https://ghz.sh/

```bash
# Install
go install github.com/bojand/ghz/cmd/ghz@latest

# Test CreateCustomer
ghz --insecure \
  --proto GrpcContracts/Protos/customers.proto \
  --call customers.CustomerService/CreateCustomer \
  -d '{
    "first_name": "Load",
    "last_name": "Test",
    "email": "load.test@example.com",
    "phone": "+1234567890"
  }' \
  -n 1000 \
  -c 50 \
  localhost:5001
```

This will send 1000 requests with 50 concurrent connections.
