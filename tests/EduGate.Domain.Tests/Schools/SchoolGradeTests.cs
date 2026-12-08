using EduGate.Domain.Schools;

namespace EduGate.Domain.Tests.Schools;

public class SchoolGradeTests
{
    private static SchoolGrade NewGrade(int capacity) =>
        School.Create("Test High", -26.1076, 28.0567).AddGrade(8, capacity);

    [Fact]
    public void New_grade_has_all_seats_free()
    {
        var grade = NewGrade(30);

        Assert.Equal(30, grade.Capacity);
        Assert.Equal(0, grade.AcceptedCount);
        Assert.Equal(30, grade.SeatsRemaining);
    }

    [Fact]
    public void ReserveSeat_uses_one_seat()
    {
        var grade = NewGrade(2);

        grade.ReserveSeat();

        Assert.Equal(1, grade.AcceptedCount);
        Assert.Equal(1, grade.SeatsRemaining);
    }

    [Fact]
    public void ReserveSeat_when_full_throws_and_changes_nothing()
    {
        var grade = NewGrade(1);
        grade.ReserveSeat();

        Assert.Throws<DomainException>(grade.ReserveSeat);

        Assert.Equal(1, grade.AcceptedCount);
    }

    [Fact]
    public void ReleaseSeat_returns_a_seat()
    {
        var grade = NewGrade(1);
        grade.ReserveSeat();

        grade.ReleaseSeat();

        Assert.Equal(0, grade.AcceptedCount);
        Assert.Equal(1, grade.SeatsRemaining);
    }

    [Fact]
    public void ReleaseSeat_with_none_reserved_throws()
    {
        var grade = NewGrade(5);

        Assert.Throws<DomainException>(grade.ReleaseSeat);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Capacity_must_be_positive(int capacity)
    {
        var school = School.Create("Test High", -26.1076, 28.0567);

        Assert.Throws<DomainException>(() => school.AddGrade(8, capacity));
    }

    [Fact]
    public void ChangeCapacity_below_accepted_count_throws()
    {
        var grade = NewGrade(3);
        grade.ReserveSeat();
        grade.ReserveSeat();

        Assert.Throws<DomainException>(() => grade.ChangeCapacity(1));

        Assert.Equal(3, grade.Capacity);
    }

    [Fact]
    public void ChangeCapacity_to_the_accepted_count_or_more_works()
    {
        var grade = NewGrade(3);
        grade.ReserveSeat();
        grade.ReserveSeat();

        grade.ChangeCapacity(2);

        Assert.Equal(2, grade.Capacity);
        Assert.Equal(0, grade.SeatsRemaining);
    }
}
