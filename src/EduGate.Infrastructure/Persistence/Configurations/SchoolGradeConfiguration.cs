using EduGate.Domain.Schools;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduGate.Infrastructure.Persistence.Configurations;

public sealed class SchoolGradeConfiguration : IEntityTypeConfiguration<SchoolGrade>
{
    public void Configure(EntityTypeBuilder<SchoolGrade> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("SchoolGrades", t =>
        {
            t.HasCheckConstraint("CK_SchoolGrades_Capacity", "[Capacity] > 0");
            t.HasCheckConstraint("CK_SchoolGrades_AcceptedCount", "[AcceptedCount] >= 0 AND [AcceptedCount] <= [Capacity]");
            t.HasCheckConstraint("CK_SchoolGrades_GradeLevel", "[GradeLevel] BETWEEN 0 AND 12");
        });

        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();
        builder.Property(g => g.SchoolId).IsRequired();
        builder.Property(g => g.GradeLevel).IsRequired();
        builder.Property(g => g.Capacity).IsRequired();
        builder.Property(g => g.AcceptedCount).IsRequired();

        builder.HasIndex(g => new { g.SchoolId, g.GradeLevel }).IsUnique();

        // Shadow property: the database needs it, the domain does not know it exists.
        builder.Property<byte[]>("RowVersion").IsRowVersion();
    }
}
