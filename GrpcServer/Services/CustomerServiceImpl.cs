using Grpc.Core;
using GrpcContracts.Customers;
using GrpcServer.Repositories;

namespace GrpcServer.Services;

public class CustomerServiceImpl : CustomerService.CustomerServiceBase
{
    private readonly ICustomerRepository _repository;
    private readonly ILogger<CustomerServiceImpl> _logger;

    public CustomerServiceImpl(ICustomerRepository repository, ILogger<CustomerServiceImpl> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public override async Task<CustomerResponse> GetCustomer(GetCustomerRequest request, ServerCallContext context)
    {
        try
        {
            _logger.LogInformation("Getting customer with ID: {CustomerId}", request.Id);

            if (string.IsNullOrWhiteSpace(request.Id))
            {
                return new CustomerResponse
                {
                    Success = false,
                    Message = "Customer ID is required"
                };
            }

            var customer = await _repository.GetByIdAsync(request.Id);

            if (customer == null)
            {
                return new CustomerResponse
                {
                    Success = false,
                    Message = $"Customer with ID {request.Id} not found"
                };
            }

            return new CustomerResponse
            {
                Success = true,
                Message = "Customer retrieved successfully",
                Customer = MapToProtoCustomer(customer)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting customer with ID: {CustomerId}", request.Id);
            throw new RpcException(new Status(StatusCode.Internal, "An error occurred while retrieving the customer"));
        }
    }

    public override async Task<CustomerResponse> CreateCustomer(CreateCustomerRequest request, ServerCallContext context)
    {
        try
        {
            _logger.LogInformation("Creating customer: {Email}", request.Email);

            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return new CustomerResponse
                {
                    Success = false,
                    Message = "Email is required"
                };
            }

            var customer = new Models.Customer
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email,
                Phone = request.Phone,
                Address = request.Address != null ? new Models.Address
                {
                    Street = request.Address.Street,
                    City = request.Address.City,
                    State = request.Address.State,
                    PostalCode = request.Address.PostalCode,
                    Country = request.Address.Country
                } : null
            };

            var created = await _repository.CreateAsync(customer);

            return new CustomerResponse
            {
                Success = true,
                Message = "Customer created successfully",
                Customer = MapToProtoCustomer(created)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating customer");
            throw new RpcException(new Status(StatusCode.Internal, "An error occurred while creating the customer"));
        }
    }

    public override async Task<CustomerResponse> UpdateCustomer(UpdateCustomerRequest request, ServerCallContext context)
    {
        try
        {
            _logger.LogInformation("Updating customer with ID: {CustomerId}", request.Id);

            if (string.IsNullOrWhiteSpace(request.Id))
            {
                return new CustomerResponse
                {
                    Success = false,
                    Message = "Customer ID is required"
                };
            }

            var existing = await _repository.GetByIdAsync(request.Id);
            if (existing == null)
            {
                return new CustomerResponse
                {
                    Success = false,
                    Message = $"Customer with ID {request.Id} not found"
                };
            }

            existing.FirstName = request.FirstName;
            existing.LastName = request.LastName;
            existing.Email = request.Email;
            existing.Phone = request.Phone;
            existing.Address = request.Address != null ? new Models.Address
            {
                Street = request.Address.Street,
                City = request.Address.City,
                State = request.Address.State,
                PostalCode = request.Address.PostalCode,
                Country = request.Address.Country
            } : null;

            var updated = await _repository.UpdateAsync(existing);

            return new CustomerResponse
            {
                Success = true,
                Message = "Customer updated successfully",
                Customer = MapToProtoCustomer(updated!)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating customer with ID: {CustomerId}", request.Id);
            throw new RpcException(new Status(StatusCode.Internal, "An error occurred while updating the customer"));
        }
    }

    public override async Task<DeleteCustomerResponse> DeleteCustomer(DeleteCustomerRequest request, ServerCallContext context)
    {
        try
        {
            _logger.LogInformation("Deleting customer with ID: {CustomerId}", request.Id);

            if (string.IsNullOrWhiteSpace(request.Id))
            {
                return new DeleteCustomerResponse
                {
                    Success = false,
                    Message = "Customer ID is required"
                };
            }

            var deleted = await _repository.DeleteAsync(request.Id);

            if (!deleted)
            {
                return new DeleteCustomerResponse
                {
                    Success = false,
                    Message = $"Customer with ID {request.Id} not found"
                };
            }

            return new DeleteCustomerResponse
            {
                Success = true,
                Message = "Customer deleted successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting customer with ID: {CustomerId}", request.Id);
            throw new RpcException(new Status(StatusCode.Internal, "An error occurred while deleting the customer"));
        }
    }

    public override async Task<ListCustomersResponse> ListCustomers(ListCustomersRequest request, ServerCallContext context)
    {
        try
        {
            _logger.LogInformation("Listing customers - Page: {PageNumber}, Size: {PageSize}", 
                request.PageNumber, request.PageSize);

            var pageSize = request.PageSize > 0 ? request.PageSize : 10;
            var pageNumber = request.PageNumber > 0 ? request.PageNumber : 1;

            var (customers, totalCount) = await _repository.ListAsync(pageSize, pageNumber);

            var response = new ListCustomersResponse
            {
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            response.Customers.AddRange(customers.Select(MapToProtoCustomer));

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error listing customers");
            throw new RpcException(new Status(StatusCode.Internal, "An error occurred while listing customers"));
        }
    }

    public override async Task StreamCustomers(StreamCustomersRequest request, 
        IServerStreamWriter<CustomerResponse> responseStream, ServerCallContext context)
    {
        try
        {
            _logger.LogInformation("Streaming all customers");

            var customersStream = await _repository.StreamAllAsync();

            await foreach (var customer in customersStream)
            {
                if (context.CancellationToken.IsCancellationRequested)
                {
                    _logger.LogInformation("Customer streaming cancelled by client");
                    break;
                }

                await responseStream.WriteAsync(new CustomerResponse
                {
                    Success = true,
                    Message = "Customer streamed",
                    Customer = MapToProtoCustomer(customer)
                });
            }

            _logger.LogInformation("Customer streaming completed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error streaming customers");
            throw new RpcException(new Status(StatusCode.Internal, "An error occurred while streaming customers"));
        }
    }

    private static Customer MapToProtoCustomer(Models.Customer customer)
    {
        var protoCustomer = new Customer
        {
            Id = customer.Id,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            Email = customer.Email,
            Phone = customer.Phone,
            CreatedAt = customer.CreatedAt,
            UpdatedAt = customer.UpdatedAt
        };

        if (customer.Address != null)
        {
            protoCustomer.Address = new Address
            {
                Street = customer.Address.Street,
                City = customer.Address.City,
                State = customer.Address.State,
                PostalCode = customer.Address.PostalCode,
                Country = customer.Address.Country
            };
        }

        return protoCustomer;
    }
}
