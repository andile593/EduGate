using EduGate.Domain.Applications;

namespace EduGate.Domain.Tests.Applications;

public class SchoolApplicationTests
{
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);

    private static SchoolApplication NewDraft() =>
        SchoolApplication.Start(Guid.NewGuid(), Guid.NewGuid(), Actor, Now);

    [Fact]
    public void Start_creates_a_draft_with_one_history_row()
    {
        var app = NewDraft();

        Assert.Equal(ApplicationStatus.Draft, app.Status);
        var first = Assert.Single(app.History);
        Assert.Null(first.From);
        Assert.Equal(ApplicationStatus.Draft, first.To);
    }

    [Fact]
    public void Start_rejects_empty_ids()
    {
        Assert.Throws<DomainException>(() =>
            SchoolApplication.Start(Guid.Empty, Guid.NewGuid(), Actor, Now));
        Assert.Throws<DomainException>(() =>
            SchoolApplication.Start(Guid.NewGuid(), Guid.Empty, Actor, Now));
    }

    [Fact]
    public void A_valid_transition_updates_status_and_appends_history()
    {
        var app = NewDraft();

        app.TransitionTo(ApplicationStatus.Submitted, Actor, Now.AddMinutes(1));

        Assert.Equal(ApplicationStatus.Submitted, app.Status);
        Assert.Equal(2, app.History.Count);
        var last = app.History[^1];
        Assert.Equal(ApplicationStatus.Draft, last.From);
        Assert.Equal(ApplicationStatus.Submitted, last.To);
        Assert.Equal(Actor, last.ActorId);
    }

    [Fact]
    public void An_invalid_transition_changes_nothing()
    {
        var app = NewDraft();

        Assert.Throws<DomainException>(() =>
            app.TransitionTo(ApplicationStatus.Accepted, Actor, Now));

        Assert.Equal(ApplicationStatus.Draft, app.Status);
        Assert.Single(app.History);
    }

    [Fact]
    public void Rejecting_requires_a_reason()
    {
        var app = NewDraft();
        app.TransitionTo(ApplicationStatus.Submitted, Actor, Now);
        app.TransitionTo(ApplicationStatus.UnderReview, Actor, Now);

        Assert.Throws<DomainException>(() =>
            app.TransitionTo(ApplicationStatus.Rejected, Actor, Now, reason: "  "));

        app.TransitionTo(ApplicationStatus.Rejected, Actor, Now, "Grade not offered");
        Assert.Equal(ApplicationStatus.Rejected, app.Status);
    }

    [Fact]
    public void Full_happy_path_records_every_step_in_order()
    {
        var app = NewDraft();
        app.TransitionTo(ApplicationStatus.Submitted, Actor, Now);
        app.TransitionTo(ApplicationStatus.UnderReview, Actor, Now);
        app.TransitionTo(ApplicationStatus.Waitlisted, Actor, Now);
        app.TransitionTo(ApplicationStatus.Accepted, Actor, Now);

        Assert.Equal(
            [ApplicationStatus.Draft, ApplicationStatus.Submitted, ApplicationStatus.UnderReview,
             ApplicationStatus.Waitlisted, ApplicationStatus.Accepted],
            app.History.Select(h => h.To));
    }

    [Fact]
    public void A_rejected_application_cannot_be_reopened()
    {
        var app = NewDraft();
        app.TransitionTo(ApplicationStatus.Submitted, Actor, Now);
        app.TransitionTo(ApplicationStatus.UnderReview, Actor, Now);
        app.TransitionTo(ApplicationStatus.Rejected, Actor, Now, "No capacity");

        Assert.Throws<DomainException>(() =>
            app.TransitionTo(ApplicationStatus.UnderReview, Actor, Now));
    }
}
