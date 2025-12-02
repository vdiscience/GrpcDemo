using GrpcServer.Models;
using Microsoft.EntityFrameworkCore;
using GrpcServer.Data;

namespace GrpcServer.Repositories;

public class EfCustomerRepository : ICustomerRepository
{
    private readonly AppDbContext _db;

    public EfCustomerRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Customer?> GetByIdAsync(string id)
    {
        return await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Customer> CreateAsync(Customer customer)
    {
        customer.Id = Guid.NewGuid().ToString();
        customer.CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        customer.UpdatedAt = customer.CreatedAt;
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return customer;
    }

    public async Task<Customer?> UpdateAsync(Customer customer)
    {
        var existing = await _db.Customers.FirstOrDefaultAsync(c => c.Id == customer.Id);
        if (existing == null) return null;

        customer.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        _db.Entry(existing).CurrentValues.SetValues(customer);
        if (customer.Address != null)
        {
            _db.Entry(existing).Reference(e => e.Address).TargetEntry?.CurrentValues.SetValues(customer.Address);
        }
        await _db.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var existing = await _db.Customers.FirstOrDefaultAsync(c => c.Id == id);
        if (existing == null) return false;
        _db.Customers.Remove(existing);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<(List<Customer> customers, int totalCount)> ListAsync(int pageSize, int pageNumber)
    {
        var query = _db.Customers.AsNoTracking().OrderBy(c => c.CreatedAt);
        var totalCount = await query.CountAsync();
        var customers = await query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
        return (customers, totalCount);
    }

    public Task<IAsyncEnumerable<Customer>> StreamAllAsync()
    {
        var asyncEnumerable = _db.Customers.AsNoTracking().AsAsyncEnumerable();
        return Task.FromResult(asyncEnumerable);
    }

    public void Dispose()
    {
        _db.Dispose();
    }
}
