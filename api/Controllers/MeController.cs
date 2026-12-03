using EventFlow.Api.DTOs;
using EventFlow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventFlow.Api.Controllers;

[Authorize]
[Route("api/me")]
public class MeController : ApiControllerBase
{
    private readonly AuthService _authService;
    private readonly BookingService _bookingService;

    public MeController(AuthService authService, BookingService bookingService)
    {
        _authService = authService;
        _bookingService = bookingService;
    }

    [HttpGet]
    public async Task<IActionResult> GetProfile() =>
        ToActionResult(await _authService.GetProfileAsync(GetUserId()));

    [HttpPut]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request) =>
        ToActionResult(await _authService.UpdateProfileAsync(GetUserId(), request));

    [HttpGet("bookings")]
    public async Task<IActionResult> GetMyBookings() =>
        Ok(await _bookingService.GetMyBookingsAsync(GetUserId()));
}
