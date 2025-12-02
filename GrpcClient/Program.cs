using Grpc.Net.Client;
using GrpcClient.Services;
using Microsoft.Extensions.Logging;

namespace GrpcClient;

class Program
{
    static async Task Main(string[] args)
    {
        // Setup logging
        using var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        var logger = loggerFactory.CreateLogger<Program>();

        logger.LogInformation("gRPC Client Starting...");
        logger.LogInformation("Connecting to server at http://localhost:5001");

        // Create gRPC channel
        using var channel = GrpcChannel.ForAddress("http://localhost:5001");

        // Create service clients
        var customerClient = new CustomerServiceClient(channel, loggerFactory.CreateLogger<CustomerServiceClient>());
        var orderClient = new OrderServiceClient(channel, loggerFactory.CreateLogger<OrderServiceClient>());

        try
        {
            logger.LogInformation("\n=== Customer Service Demo ===\n");
            await DemoCustomerService(customerClient);

            logger.LogInformation("\n=== Order Service Demo ===\n");
            await DemoOrderService(orderClient, customerClient);

            logger.LogInformation("\n=== Streaming Demo ===\n");
            await DemoStreaming(customerClient);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred during the demo");
        }

        logger.LogInformation("\nPress any key to exit...");
        Console.ReadKey();
    }

    static async Task DemoCustomerService(CustomerServiceClient client)
    {
        // Create customers
        Console.WriteLine("Creating customers...");
        var customer1 = await client.CreateCustomerAsync(
            "John", "Doe", "john.doe@example.com", "+1234567890",
            "123 Main St", "New York", "NY", "10001", "USA");

        var customer2 = await client.CreateCustomerAsync(
            "Jane", "Smith", "jane.smith@example.com", "+1987654321",
            "456 Oak Ave", "Los Angeles", "CA", "90001", "USA");

        if (customer1 != null && customer2 != null)
        {
            Console.WriteLine($"Created customer: {customer1.FirstName} {customer1.LastName} (ID: {customer1.Id})");
            Console.WriteLine($"Created customer: {customer2.FirstName} {customer2.LastName} (ID: {customer2.Id})");

            // Get customer
            Console.WriteLine("\nRetrieving customer...");
            var retrieved = await client.GetCustomerAsync(customer1.Id);
            if (retrieved != null)
            {
                Console.WriteLine($"Retrieved: {retrieved.FirstName} {retrieved.LastName} - {retrieved.Email}");
            }

            // Update customer
            Console.WriteLine("\nUpdating customer...");
            var updated = await client.UpdateCustomerAsync(
                customer1.Id, "John", "Doe Jr.", "john.doe.jr@example.com", "+1234567890",
                "123 Main St", "New York", "NY", "10001", "USA");

            if (updated != null)
            {
                Console.WriteLine($"Updated: {updated.FirstName} {updated.LastName} - {updated.Email}");
            }

            // List customers
            Console.WriteLine("\nListing customers...");
            await client.ListCustomersAsync(10, 1);
        }
    }

    static async Task DemoOrderService(OrderServiceClient orderClient, CustomerServiceClient customerClient)
    {
        // First create a customer for the order
        var customer = await customerClient.CreateCustomerAsync(
            "Bob", "Johnson", "bob.johnson@example.com", "+1555555555",
            "789 Elm St", "Chicago", "IL", "60601", "USA");

        if (customer == null)
        {
            Console.WriteLine("Failed to create customer for order demo");
            return;
        }

        Console.WriteLine($"Created customer for orders: {customer.FirstName} {customer.LastName} (ID: {customer.Id})");

        // Create order
        Console.WriteLine("\nCreating order...");
        var orderItems = new[]
        {
            ("prod-1", "Laptop", 1, 999.99),
            ("prod-2", "Mouse", 2, 29.99)
        };

        var order = await orderClient.CreateOrderAsync(customer.Id, orderItems, "Please handle with care");
        if (order != null)
        {
            Console.WriteLine($"Created order: {order.Id} - Total: ${order.TotalAmount:F2}");
            Console.WriteLine($"Items: {order.Items.Count}");
            foreach (var item in order.Items)
            {
                Console.WriteLine($"  - {item.ProductName} x{item.Quantity} @ ${item.UnitPrice:F2}");
            }

            // Update order status
            Console.WriteLine("\nUpdating order status...");
            var confirmed = await orderClient.UpdateOrderStatusAsync(order.Id, GrpcContracts.Orders.OrderStatus.Confirmed);
            if (confirmed != null)
            {
                Console.WriteLine($"Order status updated to: {confirmed.Status}");
            }

            var processing = await orderClient.UpdateOrderStatusAsync(order.Id, GrpcContracts.Orders.OrderStatus.Processing);
            if (processing != null)
            {
                Console.WriteLine($"Order status updated to: {processing.Status}");
            }

            // List orders by customer
            Console.WriteLine("\nListing orders for customer...");
            await orderClient.ListOrdersByCustomerAsync(customer.Id, 10, 1);
        }

        // Create another order and cancel it
        Console.WriteLine("\nCreating and cancelling an order...");
        var cancelOrder = await orderClient.CreateOrderAsync(customer.Id, 
            new[] { ("prod-3", "Keyboard", 1, 79.99) }, "Test order");
        
        if (cancelOrder != null)
        {
            Console.WriteLine($"Created order: {cancelOrder.Id}");
            var cancelled = await orderClient.CancelOrderAsync(cancelOrder.Id, "Customer changed mind");
            if (cancelled != null)
            {
                Console.WriteLine($"Order cancelled: {cancelled.Status}");
            }
        }

        // List all orders
        Console.WriteLine("\nListing all orders...");
        await orderClient.ListOrdersAsync(10, 1);
    }

    static async Task DemoStreaming(CustomerServiceClient client)
    {
        Console.WriteLine("Streaming all customers...");
        await client.StreamCustomersAsync();
    }
}
