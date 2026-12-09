using EduGate.Domain.Schools;

namespace EduGate.Domain.Applications;

// Keeps an application's status and its grade's seat count consistent.
public static class AdmissionDecisions
{
    public static void Accept(
        SchoolApplication application, SchoolGrade grade, Guid actorId, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(grade);
        EnsureSameGrade(application, grade);

        // Validate the transition BEFORE taking a seat, so a rejected move costs nothing.
        ApplicationStateMachine.EnsureCanTransition(application.Status, ApplicationStatus.Accepted);

        grade.ReserveSeat();
        application.TransitionTo(ApplicationStatus.Accepted, actorId, now);
    }

    public static void Withdraw(
        SchoolApplication application, SchoolGrade grade, Guid actorId, DateTimeOffset now,
        string? reason = null)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(grade);
        EnsureSameGrade(application, grade);

        var holdsSeat = application.Status == ApplicationStatus.Accepted;

        application.TransitionTo(ApplicationStatus.Withdrawn, actorId, now, reason);

        if (holdsSeat)
            grade.ReleaseSeat();
    }

    private static void EnsureSameGrade(SchoolApplication application, SchoolGrade grade)
    {
        if (application.SchoolGradeId != grade.Id)
            throw new DomainException("This application is not for the given school grade.");
    }
}
