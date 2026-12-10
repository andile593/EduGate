using EduGate.Domain.Applications;
using EduGate.Domain.Schools;

namespace EduGate.Application.Admissions;

public interface IAdmissionsStore
{
    Task<SchoolApplication?> FindApplicationAsync(Guid id, CancellationToken ct);

    Task<SchoolGrade?> FindGradeAsync(Guid id, CancellationToken ct);

    // Throws ConcurrencyConflictException if the data changed since it was loaded.
    Task SaveChangesAsync(CancellationToken ct);
}
