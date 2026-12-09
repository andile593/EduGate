using EduGate.Domain.Schools;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduGate.Infrastructure.Persistence.Configurations;

public sealed class SchoolConfiguration : IEntityTypeConfiguration<School>
{
    public void Configure(EntityTypeBuilder<School> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Schools");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Location).HasColumnType("geography").IsRequired();

        builder.HasMany(s => s.Grades)
            .WithOne()
            .HasForeignKey(g => g.SchoolId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(s => s.Grades).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
