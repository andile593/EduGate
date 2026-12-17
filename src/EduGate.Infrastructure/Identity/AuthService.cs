using EduGate.Application.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using EduGate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduGate.Infrastructure.Identity;

public sealed class AuthService(
    UserManager<ApplicationUser> users,
    JwtTokenService tokens,
    EduGateDbContext db,
    JwtOptions jwt,
    TimeProvider clock) : IAuthService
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
        var refresh = await IssueRefreshTokenAsync(user.Id, Guid.NewGuid());
        return new LoginResult(true, token, expiresAt, refresh);
    }

    private async Task<string> IssueRefreshTokenAsync(Guid userId, Guid familyId)
    {
        var (raw, _) = AddRefreshToken(userId, familyId);
        await db.SaveChangesAsync();
        return raw;
    }

    // Adds the row to the context without saving, so callers can control the transaction.
    private (string Raw, RefreshToken Row) AddRefreshToken(Guid userId, Guid familyId)
    {
        var now = clock.GetUtcNow();
        var raw = RefreshTokenHasher.NewRawToken();
        var row = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FamilyId = familyId,
            TokenHash = RefreshTokenHasher.Hash(raw),
            CreatedAt = now,
            ExpiresAt = now.AddDays(jwt.RefreshTokenDays),
        };
        db.RefreshTokens.Add(row);
        return (raw, row);
    }

    public async Task<RefreshResult> RefreshAsync(RefreshCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        var hash = RefreshTokenHasher.Hash(command.RefreshToken);
        var now = clock.GetUtcNow();

        await using var tx = await db.Database.BeginTransactionAsync();

        // The WHERE clause is the check, so only one caller can win this row.
        var consumed = await db.RefreshTokens
            .Where(t => t.TokenHash == hash
                && t.UsedAt == null
                && t.RevokedAt == null
                && t.ExpiresAt > now)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, now));

        if (consumed == 0)
        {
            var existing = await db.RefreshTokens.AsNoTracking()
                .SingleOrDefaultAsync(t => t.TokenHash == hash);

            if (existing is { UsedAt: not null, RevokedAt: null })
            {
                // Reuse: a token that was already exchanged has come back. Burn the family.
                await db.RefreshTokens
                    .Where(t => t.FamilyId == existing.FamilyId && t.RevokedAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));
            }

            await tx.CommitAsync();
            return RefreshResult.Invalid;
        }

        var old = await db.RefreshTokens.SingleAsync(t => t.TokenHash == hash);
        var user = await users.FindByIdAsync(old.UserId.ToString());
        if (user is null || await users.IsLockedOutAsync(user))
        {
            await tx.RollbackAsync();
            return RefreshResult.Invalid;
        }

        var roles = await users.GetRolesAsync(user);
        var (access, expiresAt) = tokens.Create(user, roles);
        var (raw, replacement) = AddRefreshToken(user.Id, old.FamilyId);
        old.ReplacedByTokenId = replacement.Id;
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return new RefreshResult(RefreshOutcome.Succeeded, access, expiresAt, raw);
    }

    public async Task LogoutAsync(LogoutCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        var hash = RefreshTokenHasher.Hash(command.RefreshToken);
        var now = clock.GetUtcNow();

        // One statement: find the family of the presented token and revoke what is still live.
        // Unknown tokens revoke nothing, and the caller learns nothing either way.
        await db.RefreshTokens
            .Where(t => t.RevokedAt == null
                && db.RefreshTokens.Any(p => p.TokenHash == hash && p.FamilyId == t.FamilyId))
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));
    }
}
