using EduGate.Application.Admissions;
using EduGate.Domain.Applications;
using EduGate.Domain.Schools;
using Microsoft.EntityFrameworkCore;

namespace EduGate.Infrastructure.Tests;

[Collection(SqlServerTestGroup.Name)]
public class AcceptApplicationConcurrencyTests(SqlServerFixture fixture)
{
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 9, 0, 0, TimeSpan.Zero);

    private static SchoolApplication UnderReview(Guid gradeId)
    {
        var app = SchoolApplication.Start(Guid.NewGuid(), gradeId, Actor, Now);
        app.TransitionTo(ApplicationStatus.Submitted, Actor, Now);
        app.TransitionTo(ApplicationStatus.UnderReview, Actor, Now);
        return app;
    }

    [Fact]
    public async Task Two_staff_accepting_different_applications_for_the_last_seat_produce_one_winner()
    {
        var school = School.Create($"Test High {Guid.NewGuid():N}", -26.1076, 28.0567);
        var grade = school.AddGrade(8, capacity: 1);
        var first = UnderReview(grade.Id);
        var second = UnderReview(grade.Id);

        await using (var seed = fixture.CreateContext())
        {
            seed.Schools.Add(school);
            seed.Applications.AddRange(first, second);
            await seed.SaveChangesAsync();
        }

        await using var contextA = fixture.CreateContext();
        await using var contextB = fixture.CreateContext();
        var handlerA = new AcceptApplicationHandler(new Persistence.EfAdmissionsStore(contextA), TimeProvider.System);
        var handlerB = new AcceptApplicationHandler(new Persistence.EfAdmissionsStore(contextB), TimeProvider.System);

        var outcomes = await Task.WhenAll(
            handlerA.HandleAsync(new AcceptApplicationCommand(first.Id, Actor), CancellationToken.None),
            handlerB.HandleAsync(new AcceptApplicationCommand(second.Id, Actor), CancellationToken.None));

        // Timing decides whether the loser sees a full grade or loses the save race.
        // Either way, exactly one application wins.
        Assert.Single(outcomes, o => o == AcceptOutcome.Accepted);
        Assert.All(
            outcomes.Where(o => o != AcceptOutcome.Accepted),
            o => Assert.True(o is AcceptOutcome.Conflict or AcceptOutcome.GradeFull));

        await using var verify = fixture.CreateContext();
        var storedGrade = await verify.SchoolGrades.SingleAsync(g => g.Id == grade.Id);
        var acceptedCount = await verify.Applications.CountAsync(
            a => a.SchoolGradeId == grade.Id && a.Status == ApplicationStatus.Accepted);

        Assert.Equal(1, storedGrade.AcceptedCount);
        Assert.Equal(1, acceptedCount);
    }
}
