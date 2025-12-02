using GrpcServer.Models;

namespace GrpcServer.Repositories;

public interface ICustomerRepository : IDisposable
{
    Task<Customer?> GetByIdAsync(string id);
    Task<Customer> CreateAsync(Customer customer);
    Task<Customer?> UpdateAsync(Customer customer);
    Task<bool> DeleteAsync(string id);
    Task<(List<Customer> customers, int totalCount)> ListAsync(int pageSize, int pageNumber);
    Task<IAsyncEnumerable<Customer>> StreamAllAsync();
}

public class InMemoryCustomerRepository : ICustomerRepository
{
    private readonly Dictionary<string, Customer> _customers = new();
    private readonly SemaphoreSlim _lock = new(1, 1);
    private bool _disposed;

    public async Task<Customer?> GetByIdAsync(string id)
    {
        ThrowIfDisposed();

        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            return _customers.TryGetValue(id, out var customer) ? customer : null;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Customer> CreateAsync(Customer customer)
    {
        ThrowIfDisposed();

        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            customer.Id = Guid.NewGuid().ToString();
            customer.CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            customer.UpdatedAt = customer.CreatedAt;
            _customers[customer.Id] = customer;
            return customer;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Customer?> UpdateAsync(Customer customer)
    {
        ThrowIfDisposed();

        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!_customers.ContainsKey(customer.Id))
            {
                return null;
            }

            customer.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            _customers[customer.Id] = customer;
            return customer;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<bool> DeleteAsync(string id)
    {
        ThrowIfDisposed();

        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            return _customers.Remove(id);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<(List<Customer> customers, int totalCount)> ListAsync(int pageSize, int pageNumber)
    {
        ThrowIfDisposed();

        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            var allCustomers = _customers.Values.OrderBy(c => c.CreatedAt).ToList();
            var totalCount = allCustomers.Count;

            var customers = allCustomers
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return (customers, totalCount);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<IAsyncEnumerable<Customer>> StreamAllAsync()
    {
        ThrowIfDisposed();

        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            var customers = _customers.Values.ToList();
            return StreamCustomers(customers);
        }
        finally
        {
            _lock.Release();
        }
    }

    private static async IAsyncEnumerable<Customer> StreamCustomers(List<Customer> customers)
    {
        foreach (var customer in customers)
        {
            await Task.Delay(100).ConfigureAwait(false); // Simulate streaming delay
            yield return customer;
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(InMemoryCustomerRepository));
        }
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;

        if (disposing)
        {
            // Clear non-disposable managed collections
            _customers.Clear();

            // Dispose managed disposables
            _lock.Dispose();
        }

        _disposed = true;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}
