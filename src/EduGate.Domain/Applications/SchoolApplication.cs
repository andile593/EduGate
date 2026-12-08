namespace EduGate.Domain.Applications;

public sealed class SchoolApplication
{
    private readonly List<ApplicationStatusChange> _history = [];

    private SchoolApplication(Guid id, Guid learnerId, Guid schoolGradeId)
    {
        Id = id;
        LearnerId = learnerId;
        SchoolGradeId = schoolGradeId;
    }

    public Guid Id { get; }
    public Guid LearnerId { get; }
    public Guid SchoolGradeId { get; }
    public ApplicationStatus Status { get; private set; } = ApplicationStatus.Draft;
    public IReadOnlyList<ApplicationStatusChange> History => _history;

    public static SchoolApplication Start(
        Guid learnerId, Guid schoolGradeId, Guid actorId, DateTimeOffset now)
    {
        if (learnerId == Guid.Empty) throw new DomainException("A learner is required.");
        if (schoolGradeId == Guid.Empty) throw new DomainException("A school grade is required.");
        if (actorId == Guid.Empty) throw new DomainException("An actor is required.");

        var application = new SchoolApplication(Guid.NewGuid(), learnerId, schoolGradeId);
        application._history.Add(
            new ApplicationStatusChange(null, ApplicationStatus.Draft, actorId, now, null));
        return application;
    }

    public void TransitionTo(ApplicationStatus next, Guid actorId, DateTimeOffset now, string? reason = null)
    {
        if (actorId == Guid.Empty) throw new DomainException("An actor is required.");

        ApplicationStateMachine.EnsureCanTransition(Status, next);

        if (next == ApplicationStatus.Rejected && string.IsNullOrWhiteSpace(reason))
            throw new DomainException("A reason is required when rejecting an application.");

        // The status change and its history row happen together, or not at all.
        _history.Add(new ApplicationStatusChange(Status, next, actorId, now, reason));
        Status = next;
    }
}
