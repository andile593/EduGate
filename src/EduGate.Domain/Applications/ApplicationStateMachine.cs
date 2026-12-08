namespace EduGate.Domain.Applications;

public static class ApplicationStateMachine
{
    // The single source of truth for allowed transitions.
    // Rejected and Withdrawn are terminal: nothing leaves them.
    public static bool CanTransition(ApplicationStatus current, ApplicationStatus next) =>
        (current, next) switch
        {
            (ApplicationStatus.Draft, ApplicationStatus.Submitted) => true,
            (ApplicationStatus.Draft, ApplicationStatus.Withdrawn) => true,

            (ApplicationStatus.Submitted, ApplicationStatus.UnderReview) => true,
            (ApplicationStatus.Submitted, ApplicationStatus.Withdrawn) => true,

            (ApplicationStatus.UnderReview, ApplicationStatus.Accepted) => true,
            (ApplicationStatus.UnderReview, ApplicationStatus.Waitlisted) => true,
            (ApplicationStatus.UnderReview, ApplicationStatus.Rejected) => true,

            (ApplicationStatus.Waitlisted, ApplicationStatus.Accepted) => true,
            (ApplicationStatus.Waitlisted, ApplicationStatus.Rejected) => true,
            (ApplicationStatus.Waitlisted, ApplicationStatus.Withdrawn) => true,

            (ApplicationStatus.Accepted, ApplicationStatus.Withdrawn) => true,

            _ => false
        };

    public static void EnsureCanTransition(ApplicationStatus current, ApplicationStatus next)
    {
        if (!CanTransition(current, next))
            throw new DomainException($"Cannot move an application from {current} to {next}.");
    }
}
