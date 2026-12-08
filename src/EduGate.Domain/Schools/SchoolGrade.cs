namespace EduGate.Domain.Schools;

public sealed class SchoolGrade
{
    internal SchoolGrade(Guid id, Guid schoolId, int gradeLevel, int capacity)
    {
        EnsureValidCapacity(capacity);
        Id = id;
        SchoolId = schoolId;
        GradeLevel = gradeLevel;
        Capacity = capacity;
    }

    public Guid Id { get; }
    public Guid SchoolId { get; }

    // 0 = Grade R, 1 to 12 = Grade 1 to Grade 12
    public int GradeLevel { get; }

    public int Capacity { get; private set; }
    public int AcceptedCount { get; private set; }
    public int SeatsRemaining => Capacity - AcceptedCount;

    // Strict policy: a seat can never be handed out beyond capacity.
    public void ReserveSeat()
    {
        if (SeatsRemaining <= 0)
            throw new DomainException($"Grade {GradeLevel} is full.");

        AcceptedCount++;
    }

    public void ReleaseSeat()
    {
        if (AcceptedCount <= 0)
            throw new DomainException($"Grade {GradeLevel} has no reserved seats to release.");

        AcceptedCount--;
    }

    public void ChangeCapacity(int newCapacity)
    {
        EnsureValidCapacity(newCapacity);

        if (newCapacity < AcceptedCount)
            throw new DomainException(
                $"Capacity cannot drop below the {AcceptedCount} learners already accepted.");

        Capacity = newCapacity;
    }

    private static void EnsureValidCapacity(int capacity)
    {
        if (capacity <= 0)
            throw new DomainException("Capacity must be greater than zero.");
    }
}
