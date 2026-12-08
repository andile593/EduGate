using EduGate.Domain.Geo;
using NetTopologySuite.Geometries;

namespace EduGate.Domain.Schools;

public sealed class School
{
    private const int MaxNameLength = 200;
    private readonly List<SchoolGrade> _grades = [];

    private School(Guid id, string name, Point location)
    {
        Id = id;
        Name = name;
        Location = location;
    }

    public Guid Id { get; }
    public string Name { get; }
    public Point Location { get; }
    public IReadOnlyList<SchoolGrade> Grades => _grades;

    public static School Create(string name, double latitude, double longitude)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("A school name is required.");

        var trimmed = name.Trim();
        if (trimmed.Length > MaxNameLength)
            throw new DomainException($"A school name cannot exceed {MaxNameLength} characters.");

        return new School(Guid.NewGuid(), trimmed, GeoFactory.Point(latitude, longitude));
    }

    public SchoolGrade AddGrade(int gradeLevel, int capacity)
    {
        if (gradeLevel is < 0 or > 12)
            throw new DomainException("Grade level must be between 0 (Grade R) and 12.");

        if (_grades.Any(g => g.GradeLevel == gradeLevel))
            throw new DomainException($"Grade {gradeLevel} already exists for this school.");

        var grade = new SchoolGrade(Guid.NewGuid(), Id, gradeLevel, capacity);
        _grades.Add(grade);
        return grade;
    }
}
