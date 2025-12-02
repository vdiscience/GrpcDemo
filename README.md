# gRPC Demo - Customers and Orders

A production-ready gRPC implementation in C# (.NET 10) demonstrating a microservices architecture with Customer and Order management.

## Architecture

This solution consists of three projects:

### 1. **GrpcContracts** (Shared Library)
- Contains Protocol Buffer (.proto) definitions
- Generates gRPC client and server code
- Shared between server and client projects
- Defines Customer and Order service contracts

### 2. **GrpcServer** (Server Application)
- ASP.NET Core gRPC server
- Implements CustomerService and OrderService
- In-memory repositories (thread-safe)
- Production-ready features:
  - Structured logging
  - Error handling with proper gRPC status codes
  - Input validation
  - Business logic validation (e.g., order status transitions)
  - Server reflection for development
  - Configurable message size limits

### 3. **GrpcClient** (Console Application)
- Demonstrates all gRPC operations
- Shows unary calls, server streaming, and pagination
- Comprehensive error handling
- Examples of all CRUD operations

## Features

### Customer Service
- ? Create customer with address
- ? Get customer by ID
- ? Update customer information
- ? Delete customer
- ? List customers with pagination
- ? Stream all customers (server streaming)

### Order Service
- ? Create order with multiple items
- ? Get order by ID
- ? Update order status with validation
- ? Cancel order
- ? List orders by customer (with pagination)
- ? List all orders (with pagination and status filtering)
- ? Automatic total calculation
- ? Status transition validation

## Getting Started

### Prerequisites
- .NET 10 SDK
- Visual Studio 2022 or later / VS Code / Rider

### Building the Solution

```bash
# Restore dependencies
dotnet restore

# Build all projects
dotnet build
```

### Running the Server

```bash
cd GrpcServer
dotnet run
```

The server will start on `http://localhost:5001` using HTTP/2.

### Running the Client

Open a new terminal:

```bash
cd GrpcClient
dotnet run
```

The client will execute a comprehensive demo showing:
1. Customer CRUD operations
2. Order creation and management
3. Status updates and cancellations
4. Pagination examples
5. Server streaming

## Project Structure

```
.
??? GrpcContracts/
?   ??? Protos/
?   ?   ??? customers.proto       # Customer service definition
?   ?   ??? orders.proto          # Order service definition
?   ??? GrpcContracts.csproj
?
??? GrpcServer/
?   ??? Models/
?   ?   ??? Customer.cs           # Domain model
?   ?   ??? Order.cs              # Domain model
?   ??? Repositories/
?   ?   ??? ICustomerRepository.cs # Repository pattern
?   ?   ??? IOrderRepository.cs   # Repository pattern
?   ??? Services/
?   ?   ??? CustomerServiceImpl.cs # gRPC service implementation
?   ?   ??? OrderServiceImpl.cs   # gRPC service implementation
?   ??? Program.cs
?   ??? appsettings.json
?   ??? GrpcServer.csproj
?
??? GrpcClient/
    ??? Services/
    ?   ??? CustomerServiceClient.cs # Client wrapper
    ?   ??? OrderServiceClient.cs    # Client wrapper
    ??? Program.cs
    ??? GrpcClient.csproj
```

## Production Considerations

### Implemented ?
- Thread-safe in-memory repositories with semaphore locking
- Comprehensive error handling and logging
- Input validation
- Business logic validation
- Structured logging with different levels
- Proper gRPC status codes
- Configuration management
- Message size limits
- Server reflection (dev only)
- Nullable reference types enabled
- Async/await throughout

### For Production Deployment ??
1. **Replace in-memory storage** with a real database (Entity Framework Core, Dapper, etc.)
2. **Add authentication/authorization** (JWT tokens, mTLS)
3. **Implement health checks** 
4. **Add distributed tracing** (OpenTelemetry)
5. **Configure load balancing**
6. **Add circuit breakers and retry policies** (Polly)
7. **Implement caching** (Redis, in-memory cache)
8. **Add API versioning**
9. **Set up monitoring and metrics** (Prometheus, Application Insights)
10. **Configure HTTPS/TLS** for production
11. **Add unit and integration tests**
12. **Implement request/response interceptors** for cross-cutting concerns
13. **Add deadline/timeout configuration**
14. **Configure connection pooling**

## API Documentation

### Customer Service

#### CreateCustomer
Creates a new customer with address information.

#### GetCustomer
Retrieves a customer by ID.

#### UpdateCustomer
Updates customer information.

#### DeleteCustomer
Soft or hard deletes a customer.

#### ListCustomers
Lists customers with pagination support.

#### StreamCustomers
Server-side streaming of all customers.

### Order Service

#### CreateOrder
Creates an order for a customer with items. Validates customer exists.

#### GetOrder
Retrieves an order by ID.

#### UpdateOrderStatus
Updates order status with transition validation:
- Pending ? Confirmed
- Confirmed ? Processing
- Processing ? Shipped
- Shipped ? Delivered

#### CancelOrder
Cancels an order (not allowed for Delivered/Cancelled orders).

#### ListOrdersByCustomer
Lists all orders for a specific customer with pagination.

#### ListOrders
Lists all orders with optional status filtering and pagination.

## Technologies Used

- .NET 10
- gRPC (Grpc.AspNetCore 2.64.0)
- Protocol Buffers 3
- Microsoft.Extensions.Logging
- Async/Await patterns
- Repository pattern
- Dependency injection

## License

This is a demo project for educational purposes.
