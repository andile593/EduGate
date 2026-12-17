using System.Security.Cryptography;
using EduGate.Application.Auth;
using EduGate.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using EduGate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduGate.Infrastructure.Tests;

[Collection(SqlServerTestGroup.Name)]
public sealed class AuthServiceTests : IDisposable
{
    private const string Password = "correct horse battery";
    private readonly ServiceProvider _provider;

    public AuthServiceTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);

        var jwt = new JwtOptions
        {
            Issuer = "EduGate.Tests",
            Audience = "EduGate.Tests",
            SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        };

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(fixture.ConnectionString, jwt);
        _provider = services.BuildServiceProvider();
    }

    public void Dispose() => _provider.Dispose();

    private static string NewEmail() => $"user-{Guid.NewGuid():N}@example.test";

    // A fresh scope per call, like a fresh HTTP request.
    private async Task<T> InScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    private Task<RegisterResult> RegisterAsync(string email, string password = Password) =>
        InScopeAsync(s => s.GetRequiredService<IAuthService>()
        .RegisterApplicantAsync(new RegisterApplicantCommand(email, password)));

    private Task<LoginResult> LoginAsync(string email, string password = Password) =>
        InScopeAsync(s => s.GetRequiredService<IAuthService>()
        .LoginAsync(new LoginCommand(email, password)));

    private Task<RefreshResult> RefreshAsync(string token) =>
        InScopeAsync(s => s.GetRequiredService<IAuthService>()
        .RefreshAsync(new RefreshCommand(token)));

    private Task<int> LogoutAsync(string token) =>
        InScopeAsync(async s =>
        {
            await s.GetRequiredService<IAuthService>().LogoutAsync(new LogoutCommand(token));
            return 0;
        });

    private Task<List<RefreshToken>> TokensForAsync(string email) =>
        InScopeAsync(async s =>
        {
            var user = await s.GetRequiredService<UserManager<ApplicationUser>>().FindByEmailAsync(email);
            Assert.NotNull(user);
            return await s.GetRequiredService<EduGateDbContext>().RefreshTokens
                .AsNoTracking()
                .Where(t => t.UserId == user.Id)
                .ToListAsync();
        });

    [Fact]
    public async Task A_registered_applicant_can_log_in_and_gets_the_role_claim()
    {
        var email = NewEmail();
        Assert.True((await RegisterAsync(email)).Succeeded);

        var result = await LoginAsync(email);

        Assert.True(result.Succeeded);
        var token = new JsonWebTokenHandler().ReadJsonWebToken(result.AccessToken);
        var role = Assert.Single(token.Claims, c => c.Type == "role");
        Assert.Equal(Roles.Applicant, role.Value);
    }

    [Fact]
    public async Task A_duplicate_email_is_rejected()
    {
        var email = NewEmail();
        Assert.True((await RegisterAsync(email)).Succeeded);

        var second = await RegisterAsync(email);

        Assert.False(second.Succeeded);
    }

    [Fact]
    public async Task A_password_of_11_characters_is_rejected()
    {
        var result = await RegisterAsync(NewEmail(), "elevenchars");

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task A_wrong_password_fails()
    {
        var email = NewEmail();
        Assert.True((await RegisterAsync(email)).Succeeded);

        var result = await LoginAsync(email, "not the right password");

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task An_unknown_email_fails()
    {
        var result = await LoginAsync(NewEmail());

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Registration_grants_only_the_applicant_role()
    {
        var email = NewEmail();
        Assert.True((await RegisterAsync(email)).Succeeded);

        var roles = await InScopeAsync(async s =>
        {
            var users = s.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByEmailAsync(email);
            Assert.NotNull(user);
            return await users.GetRolesAsync(user);
        });

        Assert.Equal(Roles.Applicant, Assert.Single(roles));
    }

    [Fact]
    public async Task An_account_is_locked_out_after_five_failed_login_attempts()
    {
        var email = NewEmail();
        Assert.True((await RegisterAsync(email)).Succeeded);


        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var failed = await LoginAsync(email, "definitely-wrong-password");
            Assert.False(failed.Succeeded);
        }


        var lockoutEnd = await InScopeAsync(async s =>
        {
            var users = s.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByEmailAsync(email);

            Assert.NotNull(user);
            return await users.GetLockoutEndDateAsync(user);
        });

        Assert.NotNull(lockoutEnd);
        Assert.True(lockoutEnd > DateTimeOffset.UtcNow);


        var sixthAttempt = await LoginAsync(email, Password);

        Assert.False(sixthAttempt.Succeeded);

    }

    [Fact]
    public async Task A_valid_refresh_token_is_exchanged_for_a_new_pair_in_the_same_family()
    {
        var email = NewEmail();
        Assert.True((await RegisterAsync(email)).Succeeded);
        var login = await LoginAsync(email);

        var refreshed = await RefreshAsync(login.RefreshToken!);

        Assert.Equal(RefreshOutcome.Succeeded, refreshed.Outcome);
        Assert.False(string.IsNullOrWhiteSpace(refreshed.AccessToken));
        Assert.NotEqual(login.RefreshToken, refreshed.RefreshToken);

        var rows = await TokensForAsync(email);
        Assert.Equal(2, rows.Count);
        Assert.Single(rows.Select(r => r.FamilyId).Distinct());
        var used = Assert.Single(rows, r => r.UsedAt is not null);
        var current = Assert.Single(rows, r => r.UsedAt is null);
        Assert.Equal(current.Id, used.ReplacedByTokenId);
    }

    [Fact]
    public async Task Reusing_an_exchanged_token_revokes_the_whole_family()
    {
        var email = NewEmail();
        Assert.True((await RegisterAsync(email)).Succeeded);
        var login = await LoginAsync(email);
        var first = await RefreshAsync(login.RefreshToken!);
        Assert.Equal(RefreshOutcome.Succeeded, first.Outcome);

        var replay = await RefreshAsync(login.RefreshToken!);

        Assert.Equal(RefreshOutcome.Invalid, replay.Outcome);
        Assert.All(await TokensForAsync(email), r => Assert.NotNull(r.RevokedAt));
        var afterwards = await RefreshAsync(first.RefreshToken!);
        Assert.Equal(RefreshOutcome.Invalid, afterwards.Outcome);
    }

    [Fact]
    public async Task An_expired_refresh_token_is_rejected()
    {
        var email = NewEmail();
        Assert.True((await RegisterAsync(email)).Succeeded);
        var login = await LoginAsync(email);

        await InScopeAsync(async s =>
        {
            var user = await s.GetRequiredService<UserManager<ApplicationUser>>().FindByEmailAsync(email);
            Assert.NotNull(user);
            return await s.GetRequiredService<EduGateDbContext>().RefreshTokens
                .Where(t => t.UserId == user.Id)
                .ExecuteUpdateAsync(u => u.SetProperty(t => t.ExpiresAt, DateTimeOffset.UtcNow.AddDays(-1)));
        });

        var result = await RefreshAsync(login.RefreshToken!);

        Assert.Equal(RefreshOutcome.Invalid, result.Outcome);
    }

    [Fact]
    public async Task Two_concurrent_refreshes_with_the_same_token_produce_one_winner()
    {
        var email = NewEmail();
        Assert.True((await RegisterAsync(email)).Succeeded);
        var login = await LoginAsync(email);

        var results = await Task.WhenAll(
            RefreshAsync(login.RefreshToken!),
            RefreshAsync(login.RefreshToken!));

        Assert.Single(results, r => r.Outcome == RefreshOutcome.Succeeded);
        Assert.Single(results, r => r.Outcome == RefreshOutcome.Invalid);

        // Current behaviour: the loser sees a used token and burns the family,
        // including the winner's new token. A grace window would change this.
        Assert.All(await TokensForAsync(email), r => Assert.NotNull(r.RevokedAt));
    }

    [Fact]
    public async Task Logout_revokes_the_whole_family_so_the_current_token_stops_working()
    {
        var email = NewEmail();
        Assert.True((await RegisterAsync(email)).Succeeded);
        var login = await LoginAsync(email);
        var refreshed = await RefreshAsync(login.RefreshToken!);
        Assert.Equal(RefreshOutcome.Succeeded, refreshed.Outcome);

        await LogoutAsync(refreshed.RefreshToken!);

        Assert.All(await TokensForAsync(email), r => Assert.NotNull(r.RevokedAt));
        var after = await RefreshAsync(refreshed.RefreshToken!);
        Assert.Equal(RefreshOutcome.Invalid, after.Outcome);
    }

    [Fact]
    public async Task Logout_leaves_other_families_for_the_same_user_alone()
    {
        var email = NewEmail();
        Assert.True((await RegisterAsync(email)).Succeeded);
        var school = await LoginAsync(email);
        var phone = await LoginAsync(email);

        await LogoutAsync(school.RefreshToken!);

        var stillWorks = await RefreshAsync(phone.RefreshToken!);
        Assert.Equal(RefreshOutcome.Succeeded, stillWorks.Outcome);
    }
}

