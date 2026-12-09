using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EduGate.Infrastructure.Persistence;

// Used only by `dotnet ef` at design time. Development use of the sa login only.
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<EduGateDbContext>
{
    public EduGateDbContext CreateDbContext(string[] args)
    {
        var password = Environment.GetEnvironmentVariable("MSSQL_SA_PASSWORD")
            ?? throw new InvalidOperationException("Set the MSSQL_SA_PASSWORD environment variable.");

        var connectionString = new SqlConnectionStringBuilder
        {
            DataSource = "localhost,1433",
            InitialCatalog = "EduGate",
            UserID = "sa",
            Password = password,
            TrustServerCertificate = true
        }.ConnectionString;

        var options = new DbContextOptionsBuilder<EduGateDbContext>()
            .UseSqlServer(connectionString, o => o.UseNetTopologySuite())
            .Options;

        return new EduGateDbContext(options);
    }
}
