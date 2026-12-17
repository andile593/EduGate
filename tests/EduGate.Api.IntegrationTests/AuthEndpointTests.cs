using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace EduGate.Api.IntegrationTests;

public sealed class AuthEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private const string Password = "correct horse battery";

    private sealed record LoginBody(string AccessToken, DateTimeOffset ExpiresAt, string RefreshToken);

    private sealed record MeBody(string UserId, string[] Roles);

    private static string NewEmail() => $"api-{Guid.NewGuid():N}@example.test";

    private static readonly Uri RegisterUri = new("/auth/register", UriKind.Relative);
    private static readonly Uri LoginUri = new("/auth/login", UriKind.Relative);
    private static readonly Uri MeUri = new("/auth/me", UriKind.Relative);
    private static readonly Uri RefreshUri = new("/auth/refresh", UriKind.Relative);
    private static readonly Uri LogoutUri = new("/auth/logout", UriKind.Relative);

    [Fact]
    public async Task Register_login_and_me_round_trip_with_a_real_token()
    {
        using var client = fixture.CreateClient();
        var email = NewEmail();

        using var registered = await client.PostAsJsonAsync(RegisterUri, new { email, password = Password });
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);

        using var login = await client.PostAsJsonAsync(LoginUri, new { email, password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var body = await login.Content.ReadFromJsonAsync<LoginBody>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.AccessToken));
        Assert.True(body.ExpiresAt > DateTimeOffset.UtcNow);

        using var anonymous = await client.GetAsync(MeUri);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        using var request = new HttpRequestMessage(HttpMethod.Get, MeUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        using var me = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var meBody = await me.Content.ReadFromJsonAsync<MeBody>();
        Assert.NotNull(meBody);
        Assert.Equal(Roles(), meBody.Roles);

        static string[] Roles() => ["Applicant"];
    }

    [Fact]
    public async Task A_password_shorter_than_12_characters_is_a_400_not_a_500()
    {
        using var client = fixture.CreateClient();

        using var response = await client.PostAsJsonAsync(
            RegisterUri, new { email = NewEmail(), password = "short" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"Password\"", json);
    }

    [Fact]
    public async Task A_wrong_password_and_an_unknown_email_both_return_401()
    {
        using var client = fixture.CreateClient();
        var email = NewEmail();
        using var registered = await client.PostAsJsonAsync(RegisterUri, new { email, password = Password });
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);

        using var wrong = await client.PostAsJsonAsync(LoginUri, new { email, password = "not the right one" });
        using var unknown = await client.PostAsJsonAsync(
            LoginUri, new { email = NewEmail(), password = Password });

        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
    }
    [Fact]
    public async Task Refresh_returns_a_new_pair_and_a_replayed_token_gets_401()
    {
        using var client = fixture.CreateClient();
        var email = NewEmail();
        using var registered = await client.PostAsJsonAsync(RegisterUri, new { email, password = Password });
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);

        using var login = await client.PostAsJsonAsync(LoginUri, new { email, password = Password });
        var first = await login.Content.ReadFromJsonAsync<LoginBody>();
        Assert.NotNull(first);

        using var refreshed = await client.PostAsJsonAsync(RefreshUri, new { refreshToken = first.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var second = await refreshed.Content.ReadFromJsonAsync<LoginBody>();
        Assert.NotNull(second);
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);

        using var replay = await client.PostAsJsonAsync(RefreshUri, new { refreshToken = first.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        using var garbage = await client.PostAsJsonAsync(RefreshUri, new { refreshToken = "not-a-real-token" });
        Assert.Equal(HttpStatusCode.Unauthorized, garbage.StatusCode);
    }

    [Fact]
    public async Task Logout_returns_204_even_for_an_unknown_token_and_kills_the_session()
    {
        using var client = fixture.CreateClient();
        var email = NewEmail();
        using var registered = await client.PostAsJsonAsync(RegisterUri, new { email, password = Password });
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);
        using var login = await client.PostAsJsonAsync(LoginUri, new { email, password = Password });
        var body = await login.Content.ReadFromJsonAsync<LoginBody>();
        Assert.NotNull(body);

        using var unknown = await client.PostAsJsonAsync(LogoutUri, new { refreshToken = "not-a-real-token" });
        Assert.Equal(HttpStatusCode.NoContent, unknown.StatusCode);

        using var real = await client.PostAsJsonAsync(LogoutUri, new { refreshToken = body.RefreshToken });
        Assert.Equal(HttpStatusCode.NoContent, real.StatusCode);

        using var refresh = await client.PostAsJsonAsync(RefreshUri, new { refreshToken = body.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }
}
