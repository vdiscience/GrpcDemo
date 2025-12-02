# Development Guide

## Project Structure Overview

```
GrpcDemo/
??? GrpcContracts/          # Shared contract definitions
?   ??? Protos/             # Protocol Buffer definitions
??? GrpcServer/             # Server implementation
?   ??? Models/             # Domain models
?   ??? Repositories/       # Data access layer
?   ??? Services/           # gRPC service implementations
??? GrpcClient/             # Client application
    ??? Services/           # Client service wrappers
```

## Adding a New Service

### 1. Define the Protocol Buffer (.proto file)

Create a new `.proto` file in `GrpcContracts/Protos/`:

```protobuf
syntax = "proto3";

option csharp_namespace = "GrpcContracts.YourService";

service YourService {
  rpc YourMethod (YourRequest) returns (YourResponse);
}

message YourRequest {
  string field = 1;
}

message YourResponse {
  bool success = 1;
  string message = 2;
}
```

### 2. Update GrpcContracts.csproj

Add the proto file to the project:

```xml
<ItemGroup>
  <Protobuf Include="Protos\yourservice.proto" GrpcServices="Both" />
</ItemGroup>
```

### 3. Create Server Implementation

In `GrpcServer/Services/`, create `YourServiceImpl.cs`:

```csharp
using Grpc.Core;
using GrpcContracts.YourService;

namespace GrpcServer.Services;

public class YourServiceImpl : YourService.YourServiceBase
{
    private readonly ILogger<YourServiceImpl> _logger;

    public YourServiceImpl(ILogger<YourServiceImpl> logger)
    {
        _logger = logger;
    }

    public override async Task<YourResponse> YourMethod(
        YourRequest request, 
        ServerCallContext context)
    {
        try
        {
            _logger.LogInformation("Processing request");
            
            // Your implementation here
            
            return new YourResponse
            {
                Success = true,
                Message = "Success"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing request");
            throw new RpcException(new Status(StatusCode.Internal, "An error occurred"));
        }
    }
}
```

### 4. Register Service in Program.cs

Add to `GrpcServer/Program.cs`:

```csharp
app.MapGrpcService<YourServiceImpl>();
```

### 5. Create Client Wrapper

In `GrpcClient/Services/`, create `YourServiceClient.cs`:

```csharp
using Grpc.Net.Client;
using GrpcContracts.YourService;

namespace GrpcClient.Services;

public class YourServiceClient
{
    private readonly YourService.YourServiceClient _client;

    public YourServiceClient(GrpcChannel channel)
    {
        _client = new YourService.YourServiceClient(channel);
    }

    public async Task<YourResponse> CallYourMethodAsync(string field)
    {
        var request = new YourRequest { Field = field };
        return await _client.YourMethodAsync(request);
    }
}
```

## Common Patterns

### Unary RPC (Single Request/Response)

```csharp
public override async Task<Response> Method(Request request, ServerCallContext context)
{
    // Process request
    return new Response { /* ... */ };
}
```

### Server Streaming RPC

```csharp
public override async Task StreamMethod(
    Request request, 
    IServerStreamWriter<Response> responseStream, 
    ServerCallContext context)
{
    foreach (var item in items)
    {
        if (context.CancellationToken.IsCancellationRequested)
            break;
            
        await responseStream.WriteAsync(new Response { /* ... */ });
    }
}
```

### Client Streaming RPC

```csharp
public override async Task<Response> ClientStreamMethod(
    IAsyncStreamReader<Request> requestStream, 
    ServerCallContext context)
{
    await foreach (var request in requestStream.ReadAllAsync())
    {
        // Process each request
    }
    
    return new Response { /* ... */ };
}
```

### Bidirectional Streaming RPC

```csharp
public override async Task BiDirectionalMethod(
    IAsyncStreamReader<Request> requestStream,
    IServerStreamWriter<Response> responseStream,
    ServerCallContext context)
{
    await foreach (var request in requestStream.ReadAllAsync())
    {
        var response = ProcessRequest(request);
        await responseStream.WriteAsync(response);
    }
}
```

## Error Handling Best Practices

### Server Side

```csharp
try
{
    // Validate input
    if (string.IsNullOrWhiteSpace(request.Id))
    {
        throw new RpcException(new Status(
            StatusCode.InvalidArgument, 
            "ID is required"));
    }
    
    // Business logic
    var result = await _repository.GetAsync(request.Id);
    
    if (result == null)
    {
        throw new RpcException(new Status(
            StatusCode.NotFound, 
            $"Resource {request.Id} not found"));
    }
    
    return MapToResponse(result);
}
catch (RpcException)
{
    throw; // Re-throw gRPC exceptions
}
catch (Exception ex)
{
    _logger.LogError(ex, "Unexpected error");
    throw new RpcException(new Status(
        StatusCode.Internal, 
        "An internal error occurred"));
}
```

### Client Side

```csharp
try
{
    var response = await _client.MethodAsync(request);
    return response;
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
{
    _logger.LogWarning("Resource not found");
    return null;
}
catch (RpcException ex)
{
    _logger.LogError(ex, "RPC error: {Status}", ex.Status);
    throw;
}
```

## Testing

### Unit Testing Services

```csharp
[Fact]
public async Task GetCustomer_ValidId_ReturnsCustomer()
{
    // Arrange
    var mockRepo = new Mock<ICustomerRepository>();
    var mockLogger = new Mock<ILogger<CustomerServiceImpl>>();
    var service = new CustomerServiceImpl(mockRepo.Object, mockLogger.Object);
    
    mockRepo.Setup(r => r.GetByIdAsync("1"))
        .ReturnsAsync(new Customer { Id = "1", FirstName = "John" });
    
    var request = new GetCustomerRequest { Id = "1" };
    var context = TestServerCallContext.Create();
    
    // Act
    var response = await service.GetCustomer(request, context);
    
    // Assert
    Assert.True(response.Success);
    Assert.Equal("John", response.Customer.FirstName);
}
```

## Performance Considerations

### Message Size Limits

Configure in `Program.cs`:

```csharp
builder.Services.AddGrpc(options =>
{
    options.MaxReceiveMessageSize = 16 * 1024 * 1024; // 16 MB
    options.MaxSendMessageSize = 16 * 1024 * 1024;    // 16 MB
});
```

### Connection Keep-Alive

For long-running streams:

```csharp
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.Http2.KeepAlivePingDelay = TimeSpan.FromSeconds(30);
    options.Limits.Http2.KeepAlivePingTimeout = TimeSpan.FromSeconds(60);
});
```

### Deadlines/Timeouts

Client-side:

```csharp
var deadline = DateTime.UtcNow.AddSeconds(30);
var response = await _client.MethodAsync(
    request, 
    deadline: deadline);
```

Server-side checking:

```csharp
if (context.CancellationToken.IsCancellationRequested)
{
    throw new RpcException(new Status(
        StatusCode.DeadlineExceeded, 
        "Request deadline exceeded"));
}
```

## Deployment Checklist

- [ ] Replace in-memory repositories with persistent storage
- [ ] Add authentication/authorization
- [ ] Configure HTTPS/TLS
- [ ] Set up health checks
- [ ] Configure logging and monitoring
- [ ] Add distributed tracing
- [ ] Implement retry policies
- [ ] Configure load balancing
- [ ] Add circuit breakers
- [ ] Set appropriate timeout values
- [ ] Configure connection pooling
- [ ] Add API versioning strategy
- [ ] Set up CI/CD pipeline
- [ ] Configure containerization
- [ ] Plan for horizontal scaling
- [ ] Document API contracts

## Useful Resources

- [gRPC Official Documentation](https://grpc.io/docs/)
- [gRPC for .NET](https://docs.microsoft.com/en-us/aspnet/core/grpc/)
- [Protocol Buffers Guide](https://developers.google.com/protocol-buffers)
- [gRPC Best Practices](https://grpc.io/docs/guides/performance/)
