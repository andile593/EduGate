using EduGate.Domain.Schools;
using Microsoft.EntityFrameworkCore;

namespace EduGate.Infrastructure.Tests;

[Collection(SqlServerTestGroup.Name)]
public class SchoolPersistenceTests(SqlServerFixture fixture)
{
    private async Task<(Guid SchoolId, Guid GradeId)> SeedAsync(int capacity)
    {
        var school = School.Create($"Test High {Guid.NewGuid():N}", -26.1076, 28.0567);
        var grade = school.AddGrade(8, capacity);

        await using var context = fixture.CreateContext();
        context.Schools.Add(school);
        await context.SaveChangesAsync();

        return (school.Id, grade.Id);
    }

    [Fact]
    public async Task A_school_round_trips_with_its_location_and_grades()
    {
        var (schoolId, _) = await SeedAsync(capacity: 30);

        await using var context = fixture.CreateContext();
        var loaded = await context.Schools
            .Include(s => s.Grades)
            .SingleAsync(s => s.Id == schoolId);

        Assert.Equal(28.0567, loaded.Location.X, precision: 6);
        Assert.Equal(-26.1076, loaded.Location.Y, precision: 6);
        var grade = Assert.Single(loaded.Grades);
        Assert.Equal(30, grade.Capacity);
    }

    [Fact]
    public async Task Two_concurrent_reservations_of_the_last_seat_cannot_both_succeed()
    {
        var (_, gradeId) = await SeedAsync(capacity: 1);

        await using var contextA = fixture.CreateContext();
        await using var contextB = fixture.CreateContext();

        // Both requests read the grade while one seat is free.
        var gradeA = await contextA.SchoolGrades.SingleAsync(g => g.Id == gradeId);
        var gradeB = await contextB.SchoolGrades.SingleAsync(g => g.Id == gradeId);

        // Both pass the domain rule, because each sees SeatsRemaining == 1.
        gradeA.ReserveSeat();
        gradeB.ReserveSeat();

        await contextA.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => contextB.SaveChangesAsync());

        await using var verify = fixture.CreateContext();
        var stored = await verify.SchoolGrades.SingleAsync(g => g.Id == gradeId);
        Assert.Equal(1, stored.AcceptedCount);
    }
}
