using System.ComponentModel.DataAnnotations;
using Application.Auth;
using Microsoft.AspNetCore.Mvc;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var errors = await authService.RegisterAsync(request);
        if (errors.Count > 0)
        {
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["Identity"] = errors.ToArray()
                }));
        }

        return StatusCode(
            StatusCodes.Status201Created,
            new { message = "Registration successful. Check your email to verify your account." });
    }

    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await authService.LoginAsync(request);
        if (result.EmailNeedsVerification)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "Verify your email address before signing in." });
        }

        return result.Succeeded
            ? Ok(result.Response)
            : Unauthorized(new { message = "Invalid email or password, or the account is temporarily locked." });
    }

    [HttpGet("confirm-email")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail(
        [FromQuery, Required] int? userId,
        [FromQuery, Required] string? token)
    {
        if (userId is null or <= 0 || string.IsNullOrWhiteSpace(token))
        {
            return BadRequest(new { message = "A valid userId and token are required." });
        }

        var confirmed = await authService.ConfirmEmailAsync(userId.Value, token);
        return confirmed
            ? Ok(new { message = "Email verified. You can now sign in." })
            : BadRequest(new { message = "The confirmation link is invalid or has expired." });
    }

    [HttpPost("resend-confirmation")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ResendConfirmation(ResendConfirmationRequest request)
    {
        await authService.ResendConfirmationAsync(request.Email);
        return Ok(new { message = "If the account exists and is not verified, a confirmation email has been sent." });
    }
}
