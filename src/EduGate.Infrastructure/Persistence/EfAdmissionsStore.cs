using EduGate.Application.Admissions;
using EduGate.Domain.Applications;
using EduGate.Domain.Schools;
using Microsoft.EntityFrameworkCore;

namespace EduGate.Infrastructure.Persistence;

public sealed class EfAdmissionsStore(EduGateDbContext db) : IAdmissionsStore
{
    public Task<SchoolApplication?> FindApplicationAsync(Guid id, CancellationToken ct) =>
        db.Applications.SingleOrDefaultAsync(a => a.Id == id, ct);

    public Task<SchoolGrade?> FindGradeAsync(Guid id, CancellationToken ct) =>
        db.SchoolGrades.SingleOrDefaultAsync(g => g.Id == id, ct);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException("The data changed while the decision was being saved.");
        }
    }
}
