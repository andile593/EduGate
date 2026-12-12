using EduGate.Application.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EduGate.Infrastructure.Identity;

public sealed class AuthService(UserManager<ApplicationUser> users, JwtTokenService tokens) : IAuthService
{
    public async Task<RegisterResult> RegisterApplicantAsync(RegisterApplicantCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        var email = command.Email.Trim();
        var user = new ApplicationUser { Id = Guid.NewGuid(), UserName = email, Email = email };

        IdentityResult created;
        try
        {
            created = await users.CreateAsync(user, command.Password);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // A concurrent registration won the race for this email.
            return RegisterResult.Failure(["Registration could not be completed."]);
        }

        if (!created.Succeeded)
            return RegisterResult.Failure(created.Errors.Select(e => e.Description));

        var roleResult = await users.AddToRoleAsync(user, Roles.Applicant);
        if (!roleResult.Succeeded)
        {
            // Never leave an account without a role behind.
            await users.DeleteAsync(user);
            return RegisterResult.Failure(["Registration could not be completed."]);
        }

        return RegisterResult.Success();
    }

    public async Task<LoginResult> LoginAsync(LoginCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        var user = await users.FindByEmailAsync(command.Email.Trim());
        if (user is null)
            return LoginResult.Failed;

        if (await users.IsLockedOutAsync(user))
            return LoginResult.Failed;

        if (!await users.CheckPasswordAsync(user, command.Password))
        {
            await users.AccessFailedAsync(user);
            return LoginResult.Failed;
        }

        await users.ResetAccessFailedCountAsync(user);

        var roles = await users.GetRolesAsync(user);
        var (token, expiresAt) = tokens.Create(user, roles);
        return new LoginResult(true, token, expiresAt);
    }
}
