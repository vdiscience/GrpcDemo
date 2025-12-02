using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Grpc.Core;
using GrpcContracts.Customers;
using GrpcServer.Models;
using GrpcServer.Repositories;
using GrpcServer.Services;
using GrpcServer.Tests.Helpers;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace GrpcServer.Tests.Services;

public class CustomerServiceImplTests
{
    private readonly Mock<ICustomerRepository> _repositoryMock;
    private readonly Mock<ILogger<CustomerServiceImpl>> _loggerMock;
    private readonly CustomerServiceImpl _service;
    private readonly ServerCallContext _context;

    public CustomerServiceImplTests()
    {
        _repositoryMock = new Mock<ICustomerRepository>();
        _loggerMock = new Mock<ILogger<CustomerServiceImpl>>();
        _service = new CustomerServiceImpl(_repositoryMock.Object, _loggerMock.Object);
        _context = TestServerCallContext.Create();
    }

    [Fact]
    public async Task GetCustomer_Should_Return_Success_When_Customer_Exists()
    {
        var customerId = "cust-123";
        var customer = new Models.Customer
        {
            Id = customerId,
            FirstName = "John",
            LastName = "Doe",
            Email = "john@example.com",
            Phone = "+1234567890",
            Address = new Models.Address
            {
                Street = "123 Main St",
                City = "New York",
                State = "NY",
                PostalCode = "10001",
                Country = "USA"
            },
            CreatedAt = 1000,
            UpdatedAt = 1000
        };

        _repositoryMock.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync(customer);

        var request = new GetCustomerRequest { Id = customerId };
        var response = await _service.GetCustomer(request, _context);

        Assert.True(response.Success);
        Assert.Equal("Customer retrieved successfully", response.Message);
        Assert.NotNull(response.Customer);
        Assert.Equal(customerId, response.Customer.Id);
        Assert.Equal("John", response.Customer.FirstName);
        Assert.Equal("Doe", response.Customer.LastName);
        Assert.Equal("john@example.com", response.Customer.Email);
        Assert.NotNull(response.Customer.Address);
        Assert.Equal("New York", response.Customer.Address.City);
    }

    [Fact]
    public async Task GetCustomer_Should_Return_Failure_When_Id_Is_Empty()
    {
        var request = new GetCustomerRequest { Id = "" };
        var response = await _service.GetCustomer(request, _context);

        Assert.False(response.Success);
        Assert.Equal("Customer ID is required", response.Message);
        Assert.Null(response.Customer);
    }

    [Fact]
    public async Task GetCustomer_Should_Return_Failure_When_Customer_Not_Found()
    {
        var customerId = "non-existent";
        _repositoryMock.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync((Models.Customer?)null);

        var request = new GetCustomerRequest { Id = customerId };
        var response = await _service.GetCustomer(request, _context);

        Assert.False(response.Success);
        Assert.Contains("not found", response.Message);
        Assert.Null(response.Customer);
    }

    [Fact]
    public async Task GetCustomer_Should_Throw_RpcException_On_Repository_Error()
    {
        var customerId = "cust-123";
        _repositoryMock.Setup(r => r.GetByIdAsync(customerId)).ThrowsAsync(new Exception("Database error"));

        var request = new GetCustomerRequest { Id = customerId };

        await Assert.ThrowsAsync<RpcException>(() => _service.GetCustomer(request, _context));
    }

    [Fact]
    public async Task CreateCustomer_Should_Create_Customer_Successfully()
    {
        var createdCustomer = new Models.Customer
        {
            Id = "cust-new",
            FirstName = "Jane",
            LastName = "Smith",
            Email = "jane@example.com",
            Phone = "+1987654321",
            Address = new Models.Address
            {
                Street = "456 Oak Ave",
                City = "Los Angeles",
                State = "CA",
                PostalCode = "90001",
                Country = "USA"
            },
            CreatedAt = 2000,
            UpdatedAt = 2000
        };

        _repositoryMock.Setup(r => r.CreateAsync(It.IsAny<Models.Customer>())).ReturnsAsync(createdCustomer);

        var request = new CreateCustomerRequest
        {
            FirstName = "Jane",
            LastName = "Smith",
            Email = "jane@example.com",
            Phone = "+1987654321",
            Address = new GrpcContracts.Customers.Address
            {
                Street = "456 Oak Ave",
                City = "Los Angeles",
                State = "CA",
                PostalCode = "90001",
                Country = "USA"
            }
        };

        var response = await _service.CreateCustomer(request, _context);

        Assert.True(response.Success);
        Assert.Equal("Customer created successfully", response.Message);
        Assert.NotNull(response.Customer);
        Assert.Equal("cust-new", response.Customer.Id);
        Assert.Equal("Jane", response.Customer.FirstName);
        Assert.NotNull(response.Customer.Address);
    }

    [Fact]
    public async Task CreateCustomer_Should_Return_Failure_When_Email_Is_Empty()
    {
        var request = new CreateCustomerRequest
        {
            FirstName = "John",
            LastName = "Doe",
            Email = "",
            Phone = "+1234567890"
        };

        var response = await _service.CreateCustomer(request, _context);

        Assert.False(response.Success);
        Assert.Equal("Email is required", response.Message);
        Assert.Null(response.Customer);
    }

    [Fact]
    public async Task CreateCustomer_Should_Create_Customer_Without_Address()
    {
        var createdCustomer = new Models.Customer
        {
            Id = "cust-no-addr",
            FirstName = "Bob",
            LastName = "Johnson",
            Email = "bob@example.com",
            Phone = "+1555555555",
            Address = null,
            CreatedAt = 3000,
            UpdatedAt = 3000
        };

        _repositoryMock.Setup(r => r.CreateAsync(It.IsAny<Models.Customer>())).ReturnsAsync(createdCustomer);

        var request = new CreateCustomerRequest
        {
            FirstName = "Bob",
            LastName = "Johnson",
            Email = "bob@example.com",
            Phone = "+1555555555"
        };

        var response = await _service.CreateCustomer(request, _context);

        Assert.True(response.Success);
        Assert.NotNull(response.Customer);
        Assert.Null(response.Customer.Address);
    }

    [Fact]
    public async Task CreateCustomer_Should_Throw_RpcException_On_Repository_Error()
    {
        _repositoryMock.Setup(r => r.CreateAsync(It.IsAny<Models.Customer>())).ThrowsAsync(new Exception("Database error"));

        var request = new CreateCustomerRequest
        {
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com"
        };

        await Assert.ThrowsAsync<RpcException>(() => _service.CreateCustomer(request, _context));
    }

    [Fact]
    public async Task UpdateCustomer_Should_Update_Customer_Successfully()
    {
        var customerId = "cust-123";
        var existingCustomer = new Models.Customer
        {
            Id = customerId,
            FirstName = "John",
            LastName = "Doe",
            Email = "john@example.com",
            Phone = "+1234567890",
            CreatedAt = 1000,
            UpdatedAt = 1000
        };

        var updatedCustomer = new Models.Customer
        {
            Id = customerId,
            FirstName = "John",
            LastName = "Smith",
            Email = "john.smith@example.com",
            Phone = "+1234567890",
            Address = new Models.Address { City = "Boston" },
            CreatedAt = 1000,
            UpdatedAt = 2000
        };

        _repositoryMock.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync(existingCustomer);
        _repositoryMock.Setup(r => r.UpdateAsync(It.IsAny<Models.Customer>())).ReturnsAsync(updatedCustomer);

        var request = new UpdateCustomerRequest
        {
            Id = customerId,
            FirstName = "John",
            LastName = "Smith",
            Email = "john.smith@example.com",
            Phone = "+1234567890",
            Address = new GrpcContracts.Customers.Address { City = "Boston" }
        };

        var response = await _service.UpdateCustomer(request, _context);

        Assert.True(response.Success);
        Assert.Equal("Customer updated successfully", response.Message);
        Assert.NotNull(response.Customer);
        Assert.Equal("Smith", response.Customer.LastName);
        Assert.Equal("john.smith@example.com", response.Customer.Email);
    }

    [Fact]
    public async Task UpdateCustomer_Should_Return_Failure_When_Id_Is_Empty()
    {
        var request = new UpdateCustomerRequest
        {
            Id = "",
            FirstName = "John",
            LastName = "Doe",
            Email = "john@example.com"
        };

        var response = await _service.UpdateCustomer(request, _context);

        Assert.False(response.Success);
        Assert.Equal("Customer ID is required", response.Message);
    }

    [Fact]
    public async Task UpdateCustomer_Should_Return_Failure_When_Customer_Not_Found()
    {
        var customerId = "non-existent";
        _repositoryMock.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync((Models.Customer?)null);

        var request = new UpdateCustomerRequest
        {
            Id = customerId,
            FirstName = "John",
            LastName = "Doe",
            Email = "john@example.com"
        };

        var response = await _service.UpdateCustomer(request, _context);

        Assert.False(response.Success);
        Assert.Contains("not found", response.Message);
    }

    [Fact]
    public async Task DeleteCustomer_Should_Delete_Customer_Successfully()
    {
        var customerId = "cust-123";
        _repositoryMock.Setup(r => r.DeleteAsync(customerId)).ReturnsAsync(true);

        var request = new DeleteCustomerRequest { Id = customerId };
        var response = await _service.DeleteCustomer(request, _context);

        Assert.True(response.Success);
        Assert.Equal("Customer deleted successfully", response.Message);
    }

    [Fact]
    public async Task DeleteCustomer_Should_Return_Failure_When_Id_Is_Empty()
    {
        var request = new DeleteCustomerRequest { Id = "" };
        var response = await _service.DeleteCustomer(request, _context);

        Assert.False(response.Success);
        Assert.Equal("Customer ID is required", response.Message);
    }

    [Fact]
    public async Task DeleteCustomer_Should_Return_Failure_When_Customer_Not_Found()
    {
        var customerId = "non-existent";
        _repositoryMock.Setup(r => r.DeleteAsync(customerId)).ReturnsAsync(false);

        var request = new DeleteCustomerRequest { Id = customerId };
        var response = await _service.DeleteCustomer(request, _context);

        Assert.False(response.Success);
        Assert.Contains("not found", response.Message);
    }

    [Fact]
    public async Task DeleteCustomer_Should_Throw_RpcException_On_Repository_Error()
    {
        var customerId = "cust-123";
        _repositoryMock.Setup(r => r.DeleteAsync(customerId)).ThrowsAsync(new Exception("Database error"));

        var request = new DeleteCustomerRequest { Id = customerId };

        await Assert.ThrowsAsync<RpcException>(() => _service.DeleteCustomer(request, _context));
    }

    [Fact]
    public async Task ListCustomers_Should_Return_Paginated_Customers()
    {
        var customers = new List<Models.Customer>
        {
            new() { Id = "c1", FirstName = "John", LastName = "Doe", Email = "john@example.com" },
            new() { Id = "c2", FirstName = "Jane", LastName = "Smith", Email = "jane@example.com" },
            new() { Id = "c3", FirstName = "Bob", LastName = "Johnson", Email = "bob@example.com" }
        };

        _repositoryMock.Setup(r => r.ListAsync(10, 1))
            .ReturnsAsync((customers, 25));

        var request = new ListCustomersRequest
        {
            PageSize = 10,
            PageNumber = 1
        };

        var response = await _service.ListCustomers(request, _context);

        Assert.Equal(25, response.TotalCount);
        Assert.Equal(3, response.Customers.Count);
        Assert.Equal(1, response.PageNumber);
        Assert.Equal(10, response.PageSize);
    }

    [Fact]
    public async Task ListCustomers_Should_Use_Default_Page_Size_When_Zero()
    {
        _repositoryMock.Setup(r => r.ListAsync(10, 1))
            .ReturnsAsync((new List<Models.Customer>(), 0));

        var request = new ListCustomersRequest
        {
            PageSize = 0,
            PageNumber = 0
        };

        var response = await _service.ListCustomers(request, _context);

        Assert.Equal(10, response.PageSize);
        Assert.Equal(1, response.PageNumber);
    }

    [Fact]
    public async Task ListCustomers_Should_Throw_RpcException_On_Repository_Error()
    {
        _repositoryMock.Setup(r => r.ListAsync(It.IsAny<int>(), It.IsAny<int>()))
            .ThrowsAsync(new Exception("Database error"));

        var request = new ListCustomersRequest { PageSize = 10, PageNumber = 1 };

        await Assert.ThrowsAsync<RpcException>(() => _service.ListCustomers(request, _context));
    }

    [Fact]
    public async Task StreamCustomers_Should_Stream_All_Customers()
    {
        var customers = new List<Models.Customer>
        {
            new() { Id = "c1", FirstName = "John", LastName = "Doe", Email = "john@example.com" },
            new() { Id = "c2", FirstName = "Jane", LastName = "Smith", Email = "jane@example.com" }
        };

        async IAsyncEnumerable<Models.Customer> GetCustomersAsync()
        {
            foreach (var customer in customers)
            {
                await Task.Yield();
                yield return customer;
            }
        }

        _repositoryMock.Setup(r => r.StreamAllAsync()).ReturnsAsync(GetCustomersAsync());

        var streamWriter = new TestServerStreamWriter();
        var request = new StreamCustomersRequest();

        await _service.StreamCustomers(request, streamWriter, _context);

        Assert.Equal(2, streamWriter.WrittenMessages.Count);
        Assert.All(streamWriter.WrittenMessages, msg => Assert.True(msg.Success));
        Assert.Equal("c1", streamWriter.WrittenMessages[0].Customer.Id);
        Assert.Equal("c2", streamWriter.WrittenMessages[1].Customer.Id);
    }

    [Fact]
    public async Task StreamCustomers_Should_Handle_Cancellation()
    {
        var customers = new List<Models.Customer>
        {
            new() { Id = "c1", FirstName = "John", LastName = "Doe", Email = "john@example.com" },
            new() { Id = "c2", FirstName = "Jane", LastName = "Smith", Email = "jane@example.com" }
        };

        async IAsyncEnumerable<Models.Customer> GetCustomersAsync()
        {
            foreach (var customer in customers)
            {
                await Task.Yield();
                yield return customer;
            }
        }

        _repositoryMock.Setup(r => r.StreamAllAsync()).ReturnsAsync(GetCustomersAsync());

        var cts = new CancellationTokenSource();
        var context = TestServerCallContext.Create(cts.Token);
        var streamWriter = new TestServerStreamWriter();
        var request = new StreamCustomersRequest();

        cts.Cancel();

        await _service.StreamCustomers(request, streamWriter, context);

        Assert.Empty(streamWriter.WrittenMessages);
    }

    [Fact]
    public async Task StreamCustomers_Should_Throw_RpcException_On_Repository_Error()
    {
        _repositoryMock.Setup(r => r.StreamAllAsync()).ThrowsAsync(new Exception("Database error"));

        var streamWriter = new TestServerStreamWriter();
        var request = new StreamCustomersRequest();

        await Assert.ThrowsAsync<RpcException>(() => _service.StreamCustomers(request, streamWriter, _context));
    }

    private class TestServerStreamWriter : IServerStreamWriter<CustomerResponse>
    {
        public List<CustomerResponse> WrittenMessages { get; } = new();
        public WriteOptions? WriteOptions { get; set; }

        public Task WriteAsync(CustomerResponse message)
        {
            WrittenMessages.Add(message);
            return Task.CompletedTask;
        }
    }
}
