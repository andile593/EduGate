using System.Security.Cryptography;
using EduGate.Application.Auth;
using EduGate.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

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

}

