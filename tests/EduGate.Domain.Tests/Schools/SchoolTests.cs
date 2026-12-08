using EduGate.Domain.Schools;

namespace EduGate.Domain.Tests.Schools;

public class SchoolTests
{
    [Fact]
    public void Create_trims_the_name_and_stores_longitude_as_X()
    {
        var school = School.Create("  Parktown High  ", -26.1076, 28.0567);

        Assert.Equal("Parktown High", school.Name);
        Assert.Equal(28.0567, school.Location.X);
        Assert.Equal(-26.1076, school.Location.Y);
    }

    [Fact]
    public void Create_rejects_a_blank_name()
    {
        Assert.Throws<DomainException>(() => School.Create("   ", -26.1076, 28.0567));
    }

    [Fact]
    public void Create_rejects_a_location_outside_South_Africa()
    {
        Assert.Throws<DomainException>(() => School.Create("London High", 51.5, -0.12));
    }

    [Fact]
    public void AddGrade_rejects_a_duplicate_grade_level()
    {
        var school = School.Create("Test High", -26.1076, 28.0567);
        school.AddGrade(8, 30);

        Assert.Throws<DomainException>(() => school.AddGrade(8, 25));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(13)]
    public void AddGrade_rejects_a_level_out_of_range(int level)
    {
        var school = School.Create("Test High", -26.1076, 28.0567);

        Assert.Throws<DomainException>(() => school.AddGrade(level, 30));
    }
}
