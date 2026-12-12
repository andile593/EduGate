namespace EduGate.Application.Auth;

public sealed record RegisterApplicantCommand(string Email, string Password);

public sealed record LoginCommand(string Email, string Password);

public sealed record RegisterResult(bool Succeeded, IReadOnlyList<string> Errors)
{
    public static RegisterResult Success() => new(true, []);

    public static RegisterResult Failure(IEnumerable<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return new RegisterResult(false, errors.ToArray());
    }
}

public sealed record LoginResult(bool Succeeded, string? AccessToken, DateTimeOffset? ExpiresAt)
{
    public static LoginResult Failed { get; } = new(false, null, null);
}

public interface IAuthService
{
    Task<RegisterResult> RegisterApplicantAsync(RegisterApplicantCommand command);

    Task<LoginResult> LoginAsync(LoginCommand command);
}
