namespace EduGate.Application.Auth;

public sealed record RegisterApplicantCommand(string Email, string Password);

public sealed record LoginCommand(string Email, string Password);

public sealed record LogoutCommand(string RefreshToken);

public sealed record RegisterResult(bool Succeeded, IReadOnlyList<string> Errors)
{
    public static RegisterResult Success() => new(true, []);

    public static RegisterResult Failure(IEnumerable<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return new RegisterResult(false, errors.ToArray());
    }
}

public sealed record LoginResult(
    bool Succeeded,
    string? AccessToken,
    DateTimeOffset? ExpiresAt,
    string? RefreshToken = null)
{
    public static LoginResult Failed { get; } = new(false, null, null);
}

public sealed record RefreshCommand(string RefreshToken);

public enum RefreshOutcome
{
    Succeeded,
    Invalid,
}

public sealed record RefreshResult(
    RefreshOutcome Outcome,
    string? AccessToken,
    DateTimeOffset? ExpiresAt,
    string? RefreshToken)
{
    public static RefreshResult Invalid { get; } = new(RefreshOutcome.Invalid, null, null, null);
}

public interface IAuthService
{
    Task<RegisterResult> RegisterApplicantAsync(RegisterApplicantCommand command);

    Task<LoginResult> LoginAsync(LoginCommand command);

    Task<RefreshResult> RefreshAsync(RefreshCommand command);

    Task LogoutAsync(LogoutCommand command);
}
