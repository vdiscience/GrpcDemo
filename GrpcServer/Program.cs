using System.Net;
using GrpcServer.Services;
using GrpcServer.Repositories;
using GrpcServer.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddGrpc(options =>
{
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
    options.MaxReceiveMessageSize = 4 * 1024 * 1024; // 4 MB
    options.MaxSendMessageSize = 4 * 1024 * 1024; // 4 MB
});

builder.Services.AddGrpcReflection();

// Configure EF Core with SQL Server (memory-optimized tables)
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Server=localhost;Database=GrpcDemoEFC;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True";

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(connectionString);
});

// Register repositories using EF Core
builder.Services.AddScoped<ICustomerRepository, EfCustomerRepository>();
builder.Services.AddScoped<IOrderRepository, EfOrderRepository>();

// Configure logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Information);

// Configure Kestrel: bind explicitly to localhost OR a specific IP
builder.WebHost.ConfigureKestrel(options =>
{
    // Option A: Bind to localhost only (loopback)
    options.ListenLocalhost(5001, listenOptions =>
    {
        listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2;
    });

    // Option B: Bind to a specific IP address (uncomment and set your IP)
    // options.Listen(IPAddress.Parse("192.168.1.100"), 5001, listenOptions =>
    // {
    //     listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2;
    // });
});

var app = builder.Build();

// Apply database schema at startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // In development, recreate the database to keep schema in sync with the model for demo purposes
    if (app.Environment.IsDevelopment())
    {
        await db.Database.EnsureDeletedAsync();
    }
    await db.Database.EnsureCreatedAsync();
}

// Configure the HTTP request pipeline
app.MapGrpcService<CustomerServiceImpl>();
app.MapGrpcService<OrderServiceImpl>();

if (app.Environment.IsDevelopment())
{
    app.MapGrpcReflectionService();
}

app.MapGet("/", () => "Communication with gRPC endpoints must be made through a gRPC client. To learn how to create a client, visit: https://go.microsoft.com/fwlink/?linkid=2086909");

app.Logger.LogInformation("gRPC Server starting on port 5001");

app.Run();
