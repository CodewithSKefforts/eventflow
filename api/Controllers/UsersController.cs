using EventFlow.Api.DTOs;
using EventFlow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventFlow.Api.Controllers;

[Authorize(Roles = "SuperAdmin")]
[Route("api/users")]
public class UsersController : ApiControllerBase
{
    private readonly UserService _userService;

    public UsersController(UserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers() =>
        Ok(await _userService.GetUsersAsync());

    [HttpPut("{id:guid}/role")]
    public async Task<IActionResult> UpdateUserRole(Guid id, [FromBody] UpdateUserRoleRequest request) =>
        ToActionResult(await _userService.UpdateUserRoleAsync(id, request, GetUserId()));
}
