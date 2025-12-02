using Grpc.Core;
using Grpc.Net.Client;
using GrpcContracts.Customers;
using Microsoft.Extensions.Logging;

namespace GrpcClient.Services;

public class CustomerServiceClient : IDisposable
{
    private readonly CustomerService.CustomerServiceClient _client;
    private readonly ILogger<CustomerServiceClient> _logger;
    private bool _disposed;

    public CustomerServiceClient(GrpcChannel channel, ILogger<CustomerServiceClient> logger)
    {
        _client = new CustomerService.CustomerServiceClient(channel);
        _logger = logger;
    }

    public async Task<Customer?> CreateCustomerAsync(
        string firstName,
        string lastName,
        string email,
        string phone,
        string street,
        string city,
        string state,
        string postalCode,
        string country)
    {
        ThrowIfDisposed();

        try
        {
            var request = new CreateCustomerRequest
            {
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                Phone = phone,
                Address = new Address
                {
                    Street = street,
                    City = city,
                    State = state,
                    PostalCode = postalCode,
                    Country = country
                }
            };

            var response = await _client.CreateCustomerAsync(request);

            if (response.Success)
            {
                _logger.LogInformation("Customer created successfully: {CustomerId}", response.Customer.Id);
                return response.Customer;
            }
            else
            {
                _logger.LogWarning("Failed to create customer: {Message}", response.Message);
                return null;
            }
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "RPC error creating customer");
            return null;
        }
    }

    public async Task<Customer?> GetCustomerAsync(string id)
    {
        ThrowIfDisposed();

        try
        {
            var request = new GetCustomerRequest { Id = id };
            var response = await _client.GetCustomerAsync(request);

            if (response.Success)
            {
                _logger.LogInformation("Customer retrieved successfully: {CustomerId}", id);
                return response.Customer;
            }
            else
            {
                _logger.LogWarning("Failed to get customer: {Message}", response.Message);
                return null;
            }
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "RPC error getting customer");
            return null;
        }
    }

    public async Task<Customer?> UpdateCustomerAsync(
        string id,
        string firstName,
        string lastName,
        string email,
        string phone,
        string street,
        string city,
        string state,
        string postalCode,
        string country)
    {
        ThrowIfDisposed();

        try
        {
            var request = new UpdateCustomerRequest
            {
                Id = id,
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                Phone = phone,
                Address = new Address
                {
                    Street = street,
                    City = city,
                    State = state,
                    PostalCode = postalCode,
                    Country = country
                }
            };

            var response = await _client.UpdateCustomerAsync(request);

            if (response.Success)
            {
                _logger.LogInformation("Customer updated successfully: {CustomerId}", id);
                return response.Customer;
            }
            else
            {
                _logger.LogWarning("Failed to update customer: {Message}", response.Message);
                return null;
            }
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "RPC error updating customer");
            return null;
        }
    }

    public async Task<bool> DeleteCustomerAsync(string id)
    {
        ThrowIfDisposed();

        try
        {
            var request = new DeleteCustomerRequest { Id = id };
            var response = await _client.DeleteCustomerAsync(request);

            if (response.Success)
            {
                _logger.LogInformation("Customer deleted successfully: {CustomerId}", id);
                return true;
            }
            else
            {
                _logger.LogWarning("Failed to delete customer: {Message}", response.Message);
                return false;
            }
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "RPC error deleting customer");
            return false;
        }
    }

    public async Task<ListCustomersResponse?> ListCustomersAsync(int pageSize = 10, int pageNumber = 1)
    {
        ThrowIfDisposed();

        try
        {
            var request = new ListCustomersRequest
            {
                PageSize = pageSize,
                PageNumber = pageNumber
            };

            var response = await _client.ListCustomersAsync(request);

            _logger.LogInformation("Retrieved {Count} customers (Page {PageNumber}/{TotalPages})",
                response.Customers.Count,
                response.PageNumber,
                Math.Ceiling((double)response.TotalCount / response.PageSize));

            Console.WriteLine($"Total customers: {response.TotalCount}");
            foreach (var customer in response.Customers)
            {
                Console.WriteLine($"  - {customer.FirstName} {customer.LastName} ({customer.Email})");
            }

            return response;
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "RPC error listing customers");
            return null;
        }
    }

    public async Task StreamCustomersAsync()
    {
        ThrowIfDisposed();

        try
        {
            var request = new StreamCustomersRequest();
            using var call = _client.StreamCustomers(request);

            var count = 0;
            await foreach (var response in call.ResponseStream.ReadAllAsync())
            {
                if (response.Success && response.Customer != null)
                {
                    count++;
                    Console.WriteLine($"Streamed customer #{count}: {response.Customer.FirstName} {response.Customer.LastName}");
                }
            }

            _logger.LogInformation("Finished streaming {Count} customers", count);
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "RPC error streaming customers");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        // No owned disposable resources at present.
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(CustomerServiceClient));
        }
    }
}
