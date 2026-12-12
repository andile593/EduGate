using EduGate.Domain.Applications;
using EduGate.Domain.Schools;
using Microsoft.EntityFrameworkCore;

namespace EduGate.Infrastructure.Tests;

[Collection(SqlServerTestGroup.Name)]
public class ApplicationPersistenceTests(SqlServerFixture fixture)
{
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 9, 0, 0, TimeSpan.Zero);

    private async Task<SchoolApplication> SeedUnderReviewAsync()
    {
        var school = School.Create($"Test High {Guid.NewGuid():N}", -26.1076, 28.0567);
        var grade = school.AddGrade(8, 30);
        var application = SchoolApplication.Start(Guid.NewGuid(), grade.Id, Actor, Now);
        application.TransitionTo(ApplicationStatus.Submitted, Actor, Now.AddMinutes(1));
        application.TransitionTo(ApplicationStatus.UnderReview, Actor, Now.AddMinutes(2));

        await using var context = fixture.CreateContext();
        context.Schools.Add(school);
        context.Applications.Add(application);
        await context.SaveChangesAsync();

        return application;
    }

    [Fact]
    public async Task An_application_and_its_history_round_trip_in_order()
    {
        var saved = await SeedUnderReviewAsync();

        await using var context = fixture.CreateContext();
        var loaded = await context.Applications.SingleAsync(a => a.Id == saved.Id);

        Assert.Equal(ApplicationStatus.UnderReview, loaded.Status);
        Assert.Equal(
            [ApplicationStatus.Draft, ApplicationStatus.Submitted, ApplicationStatus.UnderReview],
            loaded.History.Select(h => h.To).ToArray());
        Assert.Null(loaded.History[0].From);
        Assert.Equal(Actor, loaded.History[2].ActorId);
    }

    [Fact]
    public async Task A_new_transition_on_a_loaded_application_is_persisted()
    {
        var saved = await SeedUnderReviewAsync();

        await using (var context = fixture.CreateContext())
        {
            var loaded = await context.Applications.SingleAsync(a => a.Id == saved.Id);
            loaded.TransitionTo(ApplicationStatus.Accepted, Actor, Now.AddMinutes(3));
            await context.SaveChangesAsync();
        }

        await using var verify = fixture.CreateContext();
        var reloaded = await verify.Applications.SingleAsync(a => a.Id == saved.Id);
        Assert.Equal(ApplicationStatus.Accepted, reloaded.Status);
        Assert.Equal(4, reloaded.History.Count);
    }

    [Fact]
    public async Task Two_staff_deciding_at_once_cannot_both_succeed()
    {
        var saved = await SeedUnderReviewAsync();

        await using var contextA = fixture.CreateContext();
        await using var contextB = fixture.CreateContext();
        var appA = await contextA.Applications.SingleAsync(a => a.Id == saved.Id);
        var appB = await contextB.Applications.SingleAsync(a => a.Id == saved.Id);

        appA.TransitionTo(ApplicationStatus.Accepted, Actor, Now.AddMinutes(3));
        appB.TransitionTo(ApplicationStatus.Waitlisted, Actor, Now.AddMinutes(3));

        await contextA.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => contextB.SaveChangesAsync());
    }
}
