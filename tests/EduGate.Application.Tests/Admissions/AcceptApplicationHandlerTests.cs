using EduGate.Application.Admissions;
using EduGate.Domain.Applications;
using EduGate.Domain.Schools;

namespace EduGate.Application.Tests.Admissions;

public class AcceptApplicationHandlerTests
{
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 9, 0, 0, TimeSpan.Zero);

    private sealed class FakeAdmissionsStore : IAdmissionsStore
    {
        public SchoolApplication? Application { get; init; }
        public SchoolGrade? Grade { get; init; }
        public bool ThrowConflictOnSave { get; init; }
        public int SaveCount { get; private set; }

        public Task<SchoolApplication?> FindApplicationAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Application is not null && Application.Id == id ? Application : null);

        public Task<SchoolGrade?> FindGradeAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Grade is not null && Grade.Id == id ? Grade : null);

        public Task SaveChangesAsync(CancellationToken ct)
        {
            if (ThrowConflictOnSave)
                throw new ConcurrencyConflictException("conflict");

            SaveCount++;
            return Task.CompletedTask;
        }
    }

    private static (SchoolApplication App, SchoolGrade Grade) Arrange(int capacity, bool underReview = true)
    {
        var grade = School.Create("Test High", -26.1076, 28.0567).AddGrade(8, capacity);
        var app = SchoolApplication.Start(Guid.NewGuid(), grade.Id, Actor, Now);
        if (underReview)
        {
            app.TransitionTo(ApplicationStatus.Submitted, Actor, Now);
            app.TransitionTo(ApplicationStatus.UnderReview, Actor, Now);
        }

        return (app, grade);
    }

    private static AcceptApplicationHandler Handler(IAdmissionsStore store) => new(store, TimeProvider.System);

    [Fact]
    public async Task Accepting_an_application_under_review_takes_a_seat_and_saves()
    {
        var (app, grade) = Arrange(capacity: 2);
        var store = new FakeAdmissionsStore { Application = app, Grade = grade };

        var outcome = await Handler(store).HandleAsync(new AcceptApplicationCommand(app.Id, Actor), CancellationToken.None);

        Assert.Equal(AcceptOutcome.Accepted, outcome);
        Assert.Equal(ApplicationStatus.Accepted, app.Status);
        Assert.Equal(1, grade.AcceptedCount);
        Assert.Equal(1, store.SaveCount);
    }

    [Fact]
    public async Task An_unknown_application_is_not_found_and_nothing_is_saved()
    {
        var (_, grade) = Arrange(capacity: 2);
        var store = new FakeAdmissionsStore { Grade = grade };

        var outcome = await Handler(store).HandleAsync(new AcceptApplicationCommand(Guid.NewGuid(), Actor), CancellationToken.None);

        Assert.Equal(AcceptOutcome.NotFound, outcome);
        Assert.Equal(0, store.SaveCount);
    }

    [Fact]
    public async Task A_draft_cannot_be_accepted_and_uses_no_seat()
    {
        var (app, grade) = Arrange(capacity: 2, underReview: false);
        var store = new FakeAdmissionsStore { Application = app, Grade = grade };

        var outcome = await Handler(store).HandleAsync(new AcceptApplicationCommand(app.Id, Actor), CancellationToken.None);

        Assert.Equal(AcceptOutcome.InvalidTransition, outcome);
        Assert.Equal(0, grade.AcceptedCount);
        Assert.Equal(0, store.SaveCount);
    }

    [Fact]
    public async Task A_full_grade_returns_GradeFull_and_leaves_the_application_unchanged()
    {
        var (app, grade) = Arrange(capacity: 1);
        grade.ReserveSeat();
        var store = new FakeAdmissionsStore { Application = app, Grade = grade };

        var outcome = await Handler(store).HandleAsync(new AcceptApplicationCommand(app.Id, Actor), CancellationToken.None);

        Assert.Equal(AcceptOutcome.GradeFull, outcome);
        Assert.Equal(ApplicationStatus.UnderReview, app.Status);
        Assert.Equal(0, store.SaveCount);
    }

    [Fact]
    public async Task A_concurrency_conflict_on_save_returns_Conflict()
    {
        var (app, grade) = Arrange(capacity: 2);
        var store = new FakeAdmissionsStore { Application = app, Grade = grade, ThrowConflictOnSave = true };

        var outcome = await Handler(store).HandleAsync(new AcceptApplicationCommand(app.Id, Actor), CancellationToken.None);

        Assert.Equal(AcceptOutcome.Conflict, outcome);
    }
}
