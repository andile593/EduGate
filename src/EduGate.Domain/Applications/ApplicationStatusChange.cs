namespace EduGate.Domain.Applications;

// Immutable history row. From is null only for the initial Draft.
public sealed record ApplicationStatusChange(
    ApplicationStatus? From,
    ApplicationStatus To,
    Guid ActorId,
    DateTimeOffset At,
    string? Reason);
