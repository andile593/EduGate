using EduGate.Application.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduGate.Infrastructure.Persistence.Configurations;

public sealed class RoleSeedConfiguration : IEntityTypeConfiguration<IdentityRole<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityRole<Guid>> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.HasData(
        Role("6f1c1a52-0b1e-4b43-9a53-2c1e5d0a0001", Roles.Applicant, "dea6b811-8c87-4c07-b989-dbc61f741669"),
        Role("6f1c1a52-0b1e-4b43-9a53-2c1e5d0a0002", Roles.School, "3c67f656-9588-4672-a65c-c47441d15797"),
        Role("6f1c1a52-0b1e-4b43-9a53-2c1e5d0a0003", Roles.Administrator, "ca2fee69-360a-4ba1-b208-fe56f16f12e3"));
    }

    private static IdentityRole<Guid> Role(string id, string name, string concurrencyStamp) =>
        new()
        {
            Id = new Guid(id),
            Name = name,
            NormalizedName = name.ToUpperInvariant(),
            ConcurrencyStamp = concurrencyStamp,
        };


    private static IdentityRole<Guid> Role(string id, string name) =>
        new() { Id = new Guid(id), Name = name, NormalizedName = name.ToUpperInvariant() };
}
