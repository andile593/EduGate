using EduGate.Domain.Applications;
using EduGate.Domain.Schools;
using EduGate.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EduGate.Infrastructure.Persistence;

public sealed class EduGateDbContext(DbContextOptions<EduGateDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<School> Schools => Set<School>();

    public DbSet<SchoolGrade> SchoolGrades => Set<SchoolGrade>();

    public DbSet<SchoolApplication> Applications => Set<SchoolApplication>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // The base call configures the Identity tables. It must come first.
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(EduGateDbContext).Assembly);
    }
}
