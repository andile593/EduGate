using System.ComponentModel.DataAnnotations;
using EduGate.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduGate.Api.Controllers;

public sealed record RegisterRequest(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128, MinimumLength = 12)] string Password);

public sealed record LoginRequest(
    [Required, StringLength(254)] string Email,
    [Required, StringLength(128)] string Password);

public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt);

[ApiController]
[Route("auth")]
public sealed class AuthController(IAuthService auth) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var result = await auth.RegisterApplicantAsync(
            new RegisterApplicantCommand(request.Email, request.Password));

        if (result.Succeeded)
            return StatusCode(StatusCodes.Status201Created);

        foreach (var error in result.Errors)
            ModelState.AddModelError("registration", error);

        return ValidationProblem(ModelState);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var result = await auth.LoginAsync(new LoginCommand(request.Email, request.Password));

        // One answer for unknown email, wrong password and locked account.
        return result.Succeeded
            ? Ok(new LoginResponse(result.AccessToken!, result.ExpiresAt!.Value))
            : Unauthorized();
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me() => Ok(new
    {
        UserId = User.FindFirst("sub")?.Value,
        Roles = User.FindAll("role").Select(c => c.Value).ToArray()
    });
}
