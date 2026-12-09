using EduGate.Domain.Applications;
using EduGate.Domain.Schools;

namespace EduGate.Domain.Tests.Applications;

public class AdmissionDecisionsTests
{
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);

    private static SchoolGrade NewGrade(int capacity) =>
        School.Create("Test High", -26.1076, 28.0567).AddGrade(8, capacity);

    private static SchoolApplication DraftFor(SchoolGrade grade) =>
        SchoolApplication.Start(Guid.NewGuid(), grade.Id, Actor, Now);

    private static SchoolApplication UnderReviewFor(SchoolGrade grade)
    {
        var app = DraftFor(grade);
        app.TransitionTo(ApplicationStatus.Submitted, Actor, Now);
        app.TransitionTo(ApplicationStatus.UnderReview, Actor, Now);
        return app;
    }

    [Fact]
    public void Accept_takes_a_seat_and_moves_the_status()
    {
        var grade = NewGrade(2);
        var app = UnderReviewFor(grade);

        AdmissionDecisions.Accept(app, grade, Actor, Now);

        Assert.Equal(ApplicationStatus.Accepted, app.Status);
        Assert.Equal(1, grade.AcceptedCount);
    }

    [Fact]
    public void Accept_when_full_throws_and_leaves_the_application_unchanged()
    {
        var grade = NewGrade(1);
        AdmissionDecisions.Accept(UnderReviewFor(grade), grade, Actor, Now);
        var second = UnderReviewFor(grade);

        Assert.Throws<DomainException>(() => AdmissionDecisions.Accept(second, grade, Actor, Now));

        Assert.Equal(ApplicationStatus.UnderReview, second.Status);
        Assert.Equal(1, grade.AcceptedCount);
    }

    [Fact]
    public void Accept_from_an_invalid_status_does_not_consume_a_seat()
    {
        var grade = NewGrade(1);
        var draft = DraftFor(grade);

        Assert.Throws<DomainException>(() => AdmissionDecisions.Accept(draft, grade, Actor, Now));

        Assert.Equal(0, grade.AcceptedCount);
        Assert.Equal(ApplicationStatus.Draft, draft.Status);
    }

    [Fact]
    public void A_waitlisted_application_can_be_accepted_once_a_seat_frees_up()
    {
        var grade = NewGrade(1);
        var first = UnderReviewFor(grade);
        AdmissionDecisions.Accept(first, grade, Actor, Now);

        var second = UnderReviewFor(grade);
        second.TransitionTo(ApplicationStatus.Waitlisted, Actor, Now);

        Assert.Throws<DomainException>(() => AdmissionDecisions.Accept(second, grade, Actor, Now));

        AdmissionDecisions.Withdraw(first, grade, Actor, Now);
        AdmissionDecisions.Accept(second, grade, Actor, Now);

        Assert.Equal(ApplicationStatus.Accepted, second.Status);
        Assert.Equal(1, grade.AcceptedCount);
    }

    [Fact]
    public void Withdrawing_an_accepted_application_frees_the_seat()
    {
        var grade = NewGrade(1);
        var app = UnderReviewFor(grade);
        AdmissionDecisions.Accept(app, grade, Actor, Now);

        AdmissionDecisions.Withdraw(app, grade, Actor, Now, "Family relocated");

        Assert.Equal(ApplicationStatus.Withdrawn, app.Status);
        Assert.Equal(0, grade.AcceptedCount);
    }

    [Fact]
    public void Withdrawing_a_draft_does_not_free_a_seat()
    {
        var grade = NewGrade(1);
        var draft = DraftFor(grade);

        AdmissionDecisions.Withdraw(draft, grade, Actor, Now);

        Assert.Equal(ApplicationStatus.Withdrawn, draft.Status);
        Assert.Equal(1, grade.SeatsRemaining);
    }

    [Fact]
    public void Accept_for_a_different_grade_throws()
    {
        var school = School.Create("Test High", -26.1076, 28.0567);
        var grade8 = school.AddGrade(8, 30);
        var grade9 = school.AddGrade(9, 30);
        var app = UnderReviewFor(grade8);

        Assert.Throws<DomainException>(() => AdmissionDecisions.Accept(app, grade9, Actor, Now));

        Assert.Equal(0, grade9.AcceptedCount);
    }
}
