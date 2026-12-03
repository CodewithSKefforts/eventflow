using EventFlow.Api.Data;
using EventFlow.Api.DTOs;
using EventFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventFlow.Api.Services;

public class EventService
{
    private readonly AppDbContext _db;

    public EventService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<EventDto>> GetPublishedEventsAsync(string? category = null, string? search = null)
    {
        var query = _db.Events
            .AsNoTracking()
            .Include(e => e.Organiser)
            .Include(e => e.WaitlistEntries)
            .Where(e => e.Status == EventStatus.Published);

        if (!string.IsNullOrWhiteSpace(category))
        {
            var trimmed = category.Trim();
            query = query.Where(e => e.Category.ToLower() == trimmed.ToLower());
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(e =>
                e.Title.ToLower().Contains(term) ||
                (e.Description != null && e.Description.ToLower().Contains(term)) ||
                e.Venue.ToLower().Contains(term));
        }

        var events = await query.OrderBy(e => e.Date).ToListAsync();
        return events.Select(ToDto).ToList();
    }

    public async Task<List<EventDto>> GetManagedEventsAsync(Guid callerId, UserRole callerRole)
    {
        var query = _db.Events
            .AsNoTracking()
            .Include(e => e.Organiser)
            .Include(e => e.WaitlistEntries)
            .AsQueryable();

        if (callerRole != UserRole.SuperAdmin)
        {
            query = query.Where(e => e.OrganiserId == callerId);
        }

        var events = await query.OrderByDescending(e => e.CreatedAt).ToListAsync();
        return events.Select(ToDto).ToList();
    }

    public async Task<ServiceResult<EventDto>> GetEventByIdAsync(Guid eventId, Guid? callerId, UserRole? callerRole)
    {
        var ev = await _db.Events
            .AsNoTracking()
            .Include(e => e.Organiser)
            .Include(e => e.WaitlistEntries)
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (ev is null)
        {
            return ServiceResult<EventDto>.Fail(StatusCodes.Status404NotFound, "Event not found.");
        }

        if (ev.Status != EventStatus.Published)
        {
            var isAuthorized = callerRole == UserRole.SuperAdmin || (callerId.HasValue && ev.OrganiserId == callerId.Value);
            if (!isAuthorized)
            {
                return ServiceResult<EventDto>.Fail(StatusCodes.Status404NotFound, "Event not found.");
            }
        }

        return ServiceResult<EventDto>.Ok(ToDto(ev));
    }

    public async Task<ServiceResult<EventDto>> CreateEventAsync(CreateEventRequest request, Guid organiserId)
    {
        var utcDate = NormalizeUtc(request.Date);
        if (utcDate <= DateTime.UtcNow)
        {
            return ServiceResult<EventDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Event date and time must be in the future.");
        }

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Category = string.IsNullOrWhiteSpace(request.Category) ? "General" : request.Category.Trim(),
            Date = utcDate,
            Venue = request.Venue.Trim(),
            Capacity = request.Capacity,
            SeatsBooked = 0,
            Status = EventStatus.Draft,
            OrganiserId = organiserId,
            CreatedAt = DateTime.UtcNow
        };

        _db.Events.Add(ev);
        await _db.SaveChangesAsync();

        await _db.Entry(ev).Reference(e => e.Organiser).LoadAsync();
        return ServiceResult<EventDto>.Created(ToDto(ev));
    }

    public async Task<ServiceResult<EventDto>> UpdateEventAsync(
        Guid eventId,
        UpdateEventRequest request,
        Guid callerId,
        UserRole callerRole)
    {
        var ev = await _db.Events
            .Include(e => e.Organiser)
            .Include(e => e.WaitlistEntries)
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (ev is null)
        {
            return ServiceResult<EventDto>.Fail(StatusCodes.Status404NotFound, "Event not found.");
        }

        if (!CanManageEvent(ev, callerId, callerRole))
        {
            return ServiceResult<EventDto>.Fail(
                StatusCodes.Status403Forbidden,
                "You do not have permission to edit this event.");
        }

        if (ev.Status == EventStatus.Cancelled)
        {
            return ServiceResult<EventDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Cancelled events cannot be edited.");
        }

        if (request.Capacity < ev.SeatsBooked)
        {
            return ServiceResult<EventDto>.Fail(
                StatusCodes.Status400BadRequest,
                $"Capacity cannot be reduced below current confirmed seats ({ev.SeatsBooked}).");
        }

        ev.Title = request.Title.Trim();
        ev.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        ev.Category = string.IsNullOrWhiteSpace(request.Category) ? "General" : request.Category.Trim();
        ev.Date = NormalizeUtc(request.Date);
        ev.Venue = request.Venue.Trim();
        ev.Capacity = request.Capacity;
        ev.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ServiceResult<EventDto>.Ok(ToDto(ev));
    }

    public async Task<ServiceResult<EventDto>> PublishEventAsync(Guid eventId, Guid callerId, UserRole callerRole)
    {
        var ev = await _db.Events
            .Include(e => e.Organiser)
            .Include(e => e.WaitlistEntries)
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (ev is null)
        {
            return ServiceResult<EventDto>.Fail(StatusCodes.Status404NotFound, "Event not found.");
        }

        if (!CanManageEvent(ev, callerId, callerRole))
        {
            return ServiceResult<EventDto>.Fail(
                StatusCodes.Status403Forbidden,
                "You do not have permission to publish this event.");
        }

        if (ev.Status == EventStatus.Cancelled)
        {
            return ServiceResult<EventDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Cancelled events cannot be published.");
        }

        if (ev.Status == EventStatus.Published)
        {
            return ServiceResult<EventDto>.Ok(ToDto(ev));
        }

        ev.Status = EventStatus.Published;
        ev.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return ServiceResult<EventDto>.Ok(ToDto(ev));
    }

    public async Task<ServiceResult<EventDto>> CancelEventAsync(Guid eventId, Guid callerId, UserRole callerRole)
    {
        var ev = await _db.Events
            .Include(e => e.Organiser)
            .Include(e => e.Bookings)
            .Include(e => e.WaitlistEntries)
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (ev is null)
        {
            return ServiceResult<EventDto>.Fail(StatusCodes.Status404NotFound, "Event not found.");
        }

        if (!CanManageEvent(ev, callerId, callerRole))
        {
            return ServiceResult<EventDto>.Fail(
                StatusCodes.Status403Forbidden,
                "You do not have permission to cancel this event.");
        }

        if (ev.Status == EventStatus.Cancelled)
        {
            return ServiceResult<EventDto>.Ok(ToDto(ev));
        }

        var now = DateTime.UtcNow;
        ev.Status = EventStatus.Cancelled;
        ev.SeatsBooked = 0;
        ev.UpdatedAt = now;

        var activeBookings = ev.Bookings.Where(b => b.Status == BookingStatus.Active).ToList();
        foreach (var booking in activeBookings)
        {
            booking.Status = BookingStatus.Cancelled;
            booking.CancelledAt = now;

            _db.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = booking.UserId,
                EventId = ev.Id,
                BookingId = booking.Id,
                Type = NotificationType.EventCancellation,
                Message = $"Event '{ev.Title}' scheduled for {ev.Date:yyyy-MM-dd HH:mm} UTC has been cancelled. Your booking was cancelled automatically.",
                CreatedAt = now
            });
        }

        var waitingEntries = ev.WaitlistEntries.Where(w => w.Status == WaitlistStatus.Waiting).ToList();
        foreach (var entry in waitingEntries)
        {
            entry.Status = WaitlistStatus.Cancelled;
            entry.UpdatedAt = now;

            _db.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = entry.UserId,
                EventId = ev.Id,
                Type = NotificationType.EventCancellation,
                Message = $"Event '{ev.Title}' has been cancelled. Your waitlist entry was closed.",
                CreatedAt = now
            });
        }

        await _db.SaveChangesAsync();
        return ServiceResult<EventDto>.Ok(ToDto(ev));
    }

    public async Task<ServiceResult<object>> DeleteEventAsync(Guid eventId, Guid callerId, UserRole callerRole)
    {
        var ev = await _db.Events
            .Include(e => e.Bookings)
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (ev is null)
        {
            return ServiceResult<object>.Fail(StatusCodes.Status404NotFound, "Event not found.");
        }

        if (!CanManageEvent(ev, callerId, callerRole))
        {
            return ServiceResult<object>.Fail(
                StatusCodes.Status403Forbidden,
                "You do not have permission to delete this event.");
        }

        var hasActiveBookings = ev.Bookings.Any(b => b.Status == BookingStatus.Active);
        if (hasActiveBookings)
        {
            return ServiceResult<object>.Fail(
                StatusCodes.Status409Conflict,
                "Cannot delete an event that has active bookings. Cancel the event instead.");
        }

        _db.Events.Remove(ev);
        await _db.SaveChangesAsync();
        return ServiceResult<object>.Ok(new { message = "Event deleted successfully." });
    }

    public static bool CanManageEvent(Event ev, Guid callerId, UserRole callerRole) =>
        callerRole == UserRole.SuperAdmin || ev.OrganiserId == callerId;

    private static DateTime NormalizeUtc(DateTime dt) =>
        dt.Kind == DateTimeKind.Utc ? dt : dt.ToUniversalTime();

    public static EventDto ToDto(Event ev) => new()
    {
        Id = ev.Id,
        Title = ev.Title,
        Description = ev.Description,
        Category = ev.Category,
        Date = ev.Date,
        Venue = ev.Venue,
        Capacity = ev.Capacity,
        SeatsBooked = ev.SeatsBooked,
        SeatsRemaining = Math.Max(0, ev.Capacity - ev.SeatsBooked),
        WaitlistCount = ev.WaitlistEntries?.Count(w => w.Status == WaitlistStatus.Waiting) ?? 0,
        Status = ev.Status.ToString(),
        OrganiserId = ev.OrganiserId,
        OrganiserName = ev.Organiser?.Name ?? string.Empty,
        CreatedAt = ev.CreatedAt
    };
}
