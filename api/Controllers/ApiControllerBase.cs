using System.Security.Claims;
using EventFlow.Api.Models;
using EventFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventFlow.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid GetUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var id)
            ? id
            : throw new UnauthorizedAccessException("User identity claim is missing.");
    }

    protected Guid? TryGetUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    protected UserRole GetUserRole()
    {
        var raw = User.FindFirstValue(ClaimTypes.Role);
        return Enum.TryParse<UserRole>(raw, ignoreCase: true, out var role)
            ? role
            : UserRole.Participant;
    }

    protected UserRole? TryGetUserRole()
    {
        var raw = User.FindFirstValue(ClaimTypes.Role);
        return Enum.TryParse<UserRole>(raw, ignoreCase: true, out var role) ? role : null;
    }

    protected IActionResult ToActionResult<T>(ServiceResult<T> result)
    {
        if (result.Success)
        {
            return result.StatusCode == StatusCodes.Status201Created
                ? StatusCode(StatusCodes.Status201Created, result.Data)
                : Ok(result.Data);
        }

        return StatusCode(result.StatusCode, new { error = result.Error });
    }
}
