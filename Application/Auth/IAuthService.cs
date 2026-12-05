using System.Security.Claims;

namespace Application.Auth;

public interface IAuthService
{
    Task<IReadOnlyCollection<string>> RegisterAsync(RegisterRequest request);
    Task<LoginResult> LoginAsync(LoginRequest request);
    Task<bool> ConfirmEmailAsync(int userId, string token);
    Task ResendConfirmationAsync(string email);
    Task<UserResponse?> GetCurrentUserAsync(ClaimsPrincipal principal);
    Task<IReadOnlyCollection<PublicUserResponse>> GetUsersAsync();
    Task<PublicUserResponse?> GetUserAsync(int id);
    Task<bool> UpdateUserAsync(int id, UpdateUserRequest request);
    Task<bool> DeleteUserAsync(int id);
}

public interface IEmailSender
{
    Task SendEmailConfirmationAsync(string email, string confirmationUrl);
}

public interface ITokenService
{
    Task<AuthResponse> CreateAccessTokenAsync(Domain.Entities.User user);
}
