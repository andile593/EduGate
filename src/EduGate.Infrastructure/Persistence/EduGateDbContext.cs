using EduGate.Domain.Schools;
using Microsoft.EntityFrameworkCore;
using EduGate.Domain.Applications;

namespace EduGate.Infrastructure.Persistence;

public sealed class EduGateDbContext(DbContextOptions<EduGateDbContext> options) : DbContext(options)
{
    public DbSet<School> Schools => Set<School>();
    public DbSet<SchoolGrade> SchoolGrades => Set<SchoolGrade>();
    public DbSet<SchoolApplication> Applications => Set<SchoolApplication>();
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EduGateDbContext).Assembly);
}
