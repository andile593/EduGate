using EduGate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;

namespace EduGate.Infrastructure.Tests;

// One throwaway SQL Server per test class, migrated with the real migrations.
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public EduGateDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<EduGateDbContext>()
            .UseSqlServer(_container.GetConnectionString(), o => o.UseNetTopologySuite())
            .Options;

        return new EduGateDbContext(options);
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();
    public string ConnectionString => _container.GetConnectionString();
}
