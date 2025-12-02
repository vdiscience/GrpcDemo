using System.Threading.Tasks;
using GrpcServer.Data;
using GrpcServer.Models;
using GrpcServer.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GrpcServer.Tests.Repositories;

public class EfCustomerRepositoryTests
{
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"CustomersDb_{Guid.NewGuid()}")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task Create_And_Get_Update_Delete_Works()
    {
        using var db = CreateDbContext();
        var repo = new EfCustomerRepository(db);

        var created = await repo.CreateAsync(new Customer
        {
            FirstName = "Jane",
            LastName = "Doe",
            Email = "jane@doe.com",
            Phone = "+1",
            Address = new Address { City = "NY" }
        });

        Assert.NotNull(created.Id);

        var fetched = await repo.GetByIdAsync(created.Id);
        Assert.NotNull(fetched);
        Assert.Equal("Jane", fetched!.FirstName);

        created.LastName = "Doe Jr";
        var updated = await repo.UpdateAsync(created);
        Assert.NotNull(updated);
        Assert.Equal("Doe Jr", updated!.LastName);

        var removed = await repo.DeleteAsync(created.Id);
        Assert.True(removed);
        Assert.Null(await repo.GetByIdAsync(created.Id));
    }
}
