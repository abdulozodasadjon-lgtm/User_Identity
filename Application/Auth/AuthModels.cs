using System.ComponentModel.DataAnnotations;

namespace Application.Auth;

public sealed class RegisterRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public required string FirstName { get; init; }

    [Required, StringLength(100, MinimumLength = 1)]
    public required string LastName { get; init; }

    [Range(0, 150)]
    public int Age { get; init; }

    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    [Required, StringLength(128, MinimumLength = 8)]
    public required string Password { get; init; }
}

public sealed class LoginRequest
{
    [Required, EmailAddress]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }
}

public sealed class ResendConfirmationRequest
{
    [Required, EmailAddress]
    public required string Email { get; init; }
}

public sealed class UpdateUserRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public required string FirstName { get; init; }

    [Required, StringLength(100, MinimumLength = 1)]
    public required string LastName { get; init; }

    [Range(0, 150)]
    public int Age { get; init; }
}

public sealed record LoginResult(
    bool Succeeded,
    bool EmailNeedsVerification,
    AuthResponse? Response);

public sealed record AuthResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string TokenType);

public sealed record UserResponse(
    int Id,
    string FirstName,
    string LastName,
    int Age,
    string Email,
    bool EmailConfirmed);

public sealed record PublicUserResponse(
    int Id,
    string FirstName,
    string LastName,
    int Age);
