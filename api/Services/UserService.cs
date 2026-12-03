using EventFlow.Api.Data;
using EventFlow.Api.DTOs;
using EventFlow.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventFlow.Api.Services;

public class UserService
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserService(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<List<UserSummaryDto>> GetUsersAsync()
    {
        var users = await _db.Users
            .AsNoTracking()
            .OrderBy(u => u.Name)
            .ToListAsync();

        return users.Select(AuthService.ToSummary).ToList();
    }

    public async Task<ServiceResult<UserSummaryDto>> UpdateUserRoleAsync(
        Guid targetUserId,
        UpdateUserRoleRequest request,
        Guid actingAdminId)
    {
        if (!Enum.TryParse<UserRole>(request.Role, ignoreCase: true, out var newRole))
        {
            return ServiceResult<UserSummaryDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Invalid role. Allowed roles: SuperAdmin, Organiser, Participant.");
        }

        var user = await _userManager.FindByIdAsync(targetUserId.ToString());
        if (user is null)
        {
            return ServiceResult<UserSummaryDto>.Fail(StatusCodes.Status404NotFound, "User not found.");
        }

        if (user.Id == actingAdminId && newRole != UserRole.SuperAdmin)
        {
            var adminCount = await _db.Users.CountAsync(u => u.Role == UserRole.SuperAdmin);
            if (adminCount <= 1)
            {
                return ServiceResult<UserSummaryDto>.Fail(
                    StatusCodes.Status400BadRequest,
                    "Cannot demote the only remaining SuperAdmin account.");
            }
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
        }

        await _userManager.AddToRoleAsync(user, newRole.ToString());
        user.Role = newRole;
        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            var errors = string.Join(" ", updateResult.Errors.Select(e => e.Description));
            return ServiceResult<UserSummaryDto>.Fail(StatusCodes.Status400BadRequest, errors);
        }

        return ServiceResult<UserSummaryDto>.Ok(AuthService.ToSummary(user));
    }
}
