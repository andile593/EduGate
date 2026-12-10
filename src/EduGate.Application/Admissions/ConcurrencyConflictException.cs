namespace EduGate.Application.Admissions;

public sealed class ConcurrencyConflictException(string message) : Exception(message);
