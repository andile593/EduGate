using EduGate.Domain.Applications;
using EduGate.Domain.Schools;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduGate.Infrastructure.Persistence.Configurations;

public sealed class SchoolApplicationConfiguration : IEntityTypeConfiguration<SchoolApplication>
{
    private const string StatusList =
        "'Draft','Submitted','UnderReview','Accepted','Waitlisted','Rejected','Withdrawn'";

    public void Configure(EntityTypeBuilder<SchoolApplication> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Applications", t =>
            t.HasCheckConstraint("CK_Applications_Status", $"[Status] IN ({StatusList})"));

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.LearnerId).IsRequired();
        builder.Property(a => a.SchoolGradeId).IsRequired();
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne<SchoolGrade>()
            .WithMany()
            .HasForeignKey(a => a.SchoolGradeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.SchoolGradeId, a.Status });
        builder.HasIndex(a => a.LearnerId);

        // Two staff deciding on the same application must not silently overwrite each other.
        builder.Property<byte[]>("RowVersion").IsRowVersion();

        builder.OwnsMany(a => a.History, h =>
        {
            h.ToTable("ApplicationStatusChanges", t =>
                t.HasCheckConstraint("CK_ApplicationStatusChanges_To", $"[ToStatus] IN ({StatusList})"));

            h.WithOwner().HasForeignKey("ApplicationId");
            h.Property<int>("Id").ValueGeneratedOnAdd();
            h.HasKey("Id");

            h.Property(c => c.From).HasColumnName("FromStatus").HasConversion<string>().HasMaxLength(20);
            h.Property(c => c.To).HasColumnName("ToStatus").HasConversion<string>().HasMaxLength(20).IsRequired();
            h.Property(c => c.ActorId).IsRequired();
            h.Property(c => c.At).IsRequired();
            h.Property(c => c.Reason).HasMaxLength(500);
        });

        builder.Navigation(a => a.History).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
