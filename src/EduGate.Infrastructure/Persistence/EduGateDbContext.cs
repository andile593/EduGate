using EduGate.Domain.Schools;
using Microsoft.EntityFrameworkCore;

namespace EduGate.Infrastructure.Persistence;

public sealed class EduGateDbContext(DbContextOptions<EduGateDbContext> options) : DbContext(options)
{
    public DbSet<School> Schools => Set<School>();
    public DbSet<SchoolGrade> SchoolGrades => Set<SchoolGrade>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EduGateDbContext).Assembly);
}
