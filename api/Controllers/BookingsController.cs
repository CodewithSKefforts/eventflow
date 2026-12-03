using EventFlow.Api.DTOs;
using EventFlow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventFlow.Api.Controllers;

[Authorize]
[Route("api")]
public class BookingsController : ApiControllerBase
{
    private readonly BookingService _bookingService;

    public BookingsController(BookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpDelete("bookings/{id:guid}")]
    public async Task<IActionResult> CancelBooking(Guid id) =>
        ToActionResult(await _bookingService.CancelBookingAsync(id, GetUserId(), GetUserRole()));

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpPut("bookings/{id:guid}/attendance")]
    public async Task<IActionResult> UpdateAttendance(Guid id, [FromBody] UpdateAttendanceRequest request) =>
        ToActionResult(await _bookingService.UpdateAttendanceAsync(id, request, GetUserId(), GetUserRole()));

    [HttpDelete("waitlist/{id:guid}")]
    public async Task<IActionResult> CancelWaitlistEntry(Guid id) =>
        ToActionResult(await _bookingService.CancelWaitlistEntryAsync(id, GetUserId(), GetUserRole()));
}
