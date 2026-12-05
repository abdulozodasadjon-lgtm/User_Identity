using System.Security.Claims;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Application.Auth;

public sealed class AuthService(
    UserManager<User> userManager,
    SignInManager<User> signInManager,
    IUserRepo userRepo,
    IEmailSender emailSender,
    ITokenService tokenService,
    IConfiguration configuration,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<IReadOnlyCollection<string>> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim();
        var user = new User
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Age = request.Age
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return result.Errors.Select(error => error.Description).ToArray();
        }

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var publicApiUrl = configuration["Email:PublicApiBaseUrl"]
            ?? throw new InvalidOperationException("Email:PublicApiBaseUrl is not configured.");
        var confirmationUrl = new Uri(
            new Uri(publicApiUrl.TrimEnd('/') + "/"),
            $"api/auth/confirm-email?userId={user.Id}&token={Uri.EscapeDataString(token)}");

        await emailSender.SendEmailConfirmationAsync(email, confirmationUrl.ToString());
        logger.LogInformation("Registered user {UserId}; email confirmation sent.", user.Id);
        return [];
    }

    public async Task<LoginResult> LoginAsync(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            logger.LogWarning("A login attempt used an unknown account.");
            return new LoginResult(false, false, null);
        }

        var result = await signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (result.IsNotAllowed && !user.EmailConfirmed)
        {
            return new LoginResult(false, true, null);
        }

        if (!result.Succeeded)
        {
            logger.LogWarning("Login failed for user {UserId}.", user.Id);
            return new LoginResult(false, false, null);
        }

        logger.LogInformation("User {UserId} signed in.", user.Id);
        return new LoginResult(true, false, await tokenService.CreateAccessTokenAsync(user));
    }

    public async Task<bool> ConfirmEmailAsync(int userId, string token)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return false;
        }

        var result = await userManager.ConfirmEmailAsync(user, token);
        if (result.Succeeded)
        {
            await GrantConfiguredAdminRoleAsync(user);
            logger.LogInformation("Email confirmed for user {UserId}.", user.Id);
        }
        else
        {
            logger.LogWarning("Email confirmation failed for user {UserId}.", user.Id);
        }

        return result.Succeeded;
    }

    public async Task ResendConfirmationAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null || user.EmailConfirmed)
        {
            return;
        }

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var publicApiUrl = configuration["Email:PublicApiBaseUrl"]
            ?? throw new InvalidOperationException("Email:PublicApiBaseUrl is not configured.");
        var confirmationUrl = new Uri(
            new Uri(publicApiUrl.TrimEnd('/') + "/"),
            $"api/auth/confirm-email?userId={user.Id}&token={Uri.EscapeDataString(token)}");

        await emailSender.SendEmailConfirmationAsync(user.Email!, confirmationUrl.ToString());
        logger.LogInformation("Resent email confirmation for user {UserId}.", user.Id);
    }

    public async Task<UserResponse?> GetCurrentUserAsync(ClaimsPrincipal principal)
    {
        var user = await userManager.GetUserAsync(principal);
        return user is null
            ? null
            : new UserResponse(
                user.Id,
                user.FirstName,
                user.LastName,
                user.Age,
                user.Email!,
                user.EmailConfirmed);
    }

    public async Task<IReadOnlyCollection<PublicUserResponse>> GetUsersAsync()
    {
        var users = await userRepo.GetListOfUsersAsync();
        return users
            .Select(user => new PublicUserResponse(
                user.Id,
                user.FirstName,
                user.LastName,
                user.Age))
            .ToArray();
    }

    public async Task<PublicUserResponse?> GetUserAsync(int id)
    {
        var user = await userRepo.GetUserAsync(id);
        return user is null
            ? null
            : new PublicUserResponse(user.Id, user.FirstName, user.LastName, user.Age);
    }

    public async Task<bool> UpdateUserAsync(int id, UpdateUserRequest request)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return false;
        }

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.Age = request.Age;
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not update user {id}: {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }

        logger.LogInformation("Admin updated user {UserId}.", id);
        return true;
    }

    public async Task<bool> DeleteUserAsync(int id)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return false;
        }

        var result = await userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not delete user {id}: {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }

        logger.LogInformation("Admin deleted user {UserId}.", id);
        return true;
    }

    private async Task GrantConfiguredAdminRoleAsync(User user)
    {
        var adminEmails = configuration.GetSection("Authentication:AdminEmails").Get<string[]>() ?? [];
        if (user.Email is null ||
            !adminEmails.Contains(user.Email, StringComparer.OrdinalIgnoreCase) ||
            await userManager.IsInRoleAsync(user, "Admin"))
        {
            return;
        }

        var result = await userManager.AddToRoleAsync(user, "Admin");
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not grant the Admin role to confirmed user {user.Id}: {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }

        logger.LogInformation("Granted Admin role to configured user {UserId}.", user.Id);
    }
}
