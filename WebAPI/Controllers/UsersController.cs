using Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/users")]
public sealed class UsersController(IAuthService authService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyCollection<PublicUserResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers()
    {
        return Ok(await authService.GetUsersAsync());
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType<PublicUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUser(int id)
    {
        var user = await authService.GetUserAsync(id);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCurrentUser()
    {
        var user = await authService.GetCurrentUserAsync(User);
        return user is null ? Unauthorized() : Ok(user);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType<PublicUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUser(int id, UpdateUserRequest request)
    {
        if (!await authService.UpdateUserAsync(id, request))
        {
            return NotFound();
        }

        return Ok(await authService.GetUserAsync(id));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUser(int id)
    {
        return await authService.DeleteUserAsync(id) ? NoContent() : NotFound();
    }
}
