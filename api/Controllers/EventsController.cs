using EventFlow.Api.DTOs;
using EventFlow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventFlow.Api.Controllers;

[Route("api/events")]
public class EventsController : ApiControllerBase
{
    private readonly EventService _eventService;
    private readonly BookingService _bookingService;

    public EventsController(EventService eventService, BookingService bookingService)
    {
        _eventService = eventService;
        _bookingService = bookingService;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetPublished([FromQuery] string? category, [FromQuery] string? search) =>
        Ok(await _eventService.GetPublishedEventsAsync(category, search));

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpGet("manage")]
    public async Task<IActionResult> GetManaged() =>
        Ok(await _eventService.GetManagedEventsAsync(GetUserId(), GetUserRole()));

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id) =>
        ToActionResult(await _eventService.GetEventByIdAsync(id, TryGetUserId(), TryGetUserRole()));

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateEventRequest request) =>
        ToActionResult(await _eventService.CreateEventAsync(request, GetUserId()));

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEventRequest request) =>
        ToActionResult(await _eventService.UpdateEventAsync(id, request, GetUserId(), GetUserRole()));

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> Publish(Guid id) =>
        ToActionResult(await _eventService.PublishEventAsync(id, GetUserId(), GetUserRole()));

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id) =>
        ToActionResult(await _eventService.CancelEventAsync(id, GetUserId(), GetUserRole()));

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id) =>
        ToActionResult(await _eventService.DeleteEventAsync(id, GetUserId(), GetUserRole()));

    [Authorize(Roles = "Participant")]
    [HttpPost("{id:guid}/bookings")]
    public async Task<IActionResult> BookSeat(Guid id) =>
        ToActionResult(await _bookingService.BookEventAsync(id, GetUserId()));

    [Authorize(Roles = "Organiser,SuperAdmin")]
    [HttpGet("{id:guid}/bookings")]
    public async Task<IActionResult> GetEventBookings(Guid id) =>
        ToActionResult(await _bookingService.GetEventBookingsAsync(id, GetUserId(), GetUserRole()));
}
