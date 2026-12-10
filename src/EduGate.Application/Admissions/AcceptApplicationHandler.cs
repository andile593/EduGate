using EduGate.Domain.Applications;

namespace EduGate.Application.Admissions;

public sealed record AcceptApplicationCommand(Guid ApplicationId, Guid ActorId);

public enum AcceptOutcome
{
    Accepted,
    NotFound,
    InvalidTransition,
    GradeFull,
    Conflict
}

public sealed class AcceptApplicationHandler(IAdmissionsStore store, TimeProvider clock)
{
    public async Task<AcceptOutcome> HandleAsync(AcceptApplicationCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        var application = await store.FindApplicationAsync(command.ApplicationId, ct);
        if (application is null)
            return AcceptOutcome.NotFound;

        var grade = await store.FindGradeAsync(application.SchoolGradeId, ct);
        if (grade is null)
            return AcceptOutcome.NotFound;

        if (!ApplicationStateMachine.CanTransition(application.Status, ApplicationStatus.Accepted))
            return AcceptOutcome.InvalidTransition;

        if (grade.SeatsRemaining <= 0)
            return AcceptOutcome.GradeFull;

        AdmissionDecisions.Accept(application, grade, command.ActorId, clock.GetUtcNow());

        try
        {
            await store.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return AcceptOutcome.Conflict;
        }

        return AcceptOutcome.Accepted;
    }
}
