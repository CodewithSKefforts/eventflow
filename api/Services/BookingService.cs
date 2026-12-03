using System.Data;
using EventFlow.Api.Data;
using EventFlow.Api.DTOs;
using EventFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventFlow.Api.Services;

/// <summary>
/// Process-wide write lock to serialize transactional seat mutations on SQLite safely.
/// </summary>
public sealed class DatabaseWriteLock
{
    public SemaphoreSlim Semaphore { get; } = new(1, 1);
}

public class BookingService
{
    private readonly AppDbContext _db;
    private readonly DatabaseWriteLock _writeLock;

    public BookingService(AppDbContext db, DatabaseWriteLock writeLock)
    {
        _db = db;
        _writeLock = writeLock;
    }

    public async Task<ServiceResult<BookingResultDto>> BookEventAsync(Guid eventId, Guid userId)
    {
        await _writeLock.Semaphore.WaitAsync();
        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == eventId);
            if (ev is null)
            {
                return ServiceResult<BookingResultDto>.Fail(StatusCodes.Status404NotFound, "Event not found.");
            }

            if (ev.Status != EventStatus.Published)
            {
                return ServiceResult<BookingResultDto>.Fail(
                    StatusCodes.Status400BadRequest,
                    "Bookings are only permitted for Published events.");
            }

            var hasActiveBooking = await _db.Bookings.AnyAsync(
                b => b.EventId == eventId && b.UserId == userId && b.Status == BookingStatus.Active);
            if (hasActiveBooking)
            {
                return ServiceResult<BookingResultDto>.Fail(
                    StatusCodes.Status409Conflict,
                    "Duplicate booking rejected: you already hold an active booking for this event.");
            }

            var hasWaitlist = await _db.WaitlistEntries.AnyAsync(
                w => w.EventId == eventId && w.UserId == userId && w.Status == WaitlistStatus.Waiting);
            if (hasWaitlist)
            {
                return ServiceResult<BookingResultDto>.Fail(
                    StatusCodes.Status409Conflict,
                    "You are already on the waitlist for this event.");
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user is null)
            {
                return ServiceResult<BookingResultDto>.Fail(StatusCodes.Status404NotFound, "User not found.");
            }

            var now = DateTime.UtcNow;

            if (ev.SeatsBooked < ev.Capacity)
            {
                var booking = new Booking
                {
                    Id = Guid.NewGuid(),
                    EventId = ev.Id,
                    UserId = userId,
                    Status = BookingStatus.Active,
                    AttendanceStatus = AttendanceStatus.Pending,
                    CreatedAt = now
                };

                ev.SeatsBooked += 1;
                ev.UpdatedAt = now;

                _db.Bookings.Add(booking);
                _db.Notifications.Add(new Notification
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    EventId = ev.Id,
                    BookingId = booking.Id,
                    Type = NotificationType.BookingConfirmation,
                    Message = $"Booking confirmed for '{ev.Title}' on {ev.Date:yyyy-MM-dd HH:mm} UTC at {ev.Venue}.",
                    CreatedAt = now
                });

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                booking.Event = ev;
                booking.User = user;

                return ServiceResult<BookingResultDto>.Created(new BookingResultDto
                {
                    Outcome = "Confirmed",
                    Message = "Seat booked successfully.",
                    Booking = ToBookingDto(booking)
                });
            }

            var waitlistEntry = new WaitlistEntry
            {
                Id = Guid.NewGuid(),
                EventId = ev.Id,
                UserId = userId,
                Status = WaitlistStatus.Waiting,
                CreatedAt = now
            };

            _db.WaitlistEntries.Add(waitlistEntry);
            _db.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                EventId = ev.Id,
                Type = NotificationType.WaitlistJoined,
                Message = $"'{ev.Title}' is currently full. You have been added to the waitlist.",
                CreatedAt = now
            });

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            waitlistEntry.Event = ev;
            waitlistEntry.User = user;

            return ServiceResult<BookingResultDto>.Created(new BookingResultDto
            {
                Outcome = "Waitlisted",
                Message = "Event is currently at full capacity. You have been added to the waitlist.",
                WaitlistEntry = ToWaitlistDto(waitlistEntry)
            });
        }
        finally
        {
            _writeLock.Semaphore.Release();
        }
    }

    public async Task<ServiceResult<BookingDto>> CancelBookingAsync(Guid bookingId, Guid callerId, UserRole callerRole)
    {
        await _writeLock.Semaphore.WaitAsync();
        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var booking = await _db.Bookings
                .Include(b => b.Event)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking is null || booking.Event is null)
            {
                return ServiceResult<BookingDto>.Fail(StatusCodes.Status404NotFound, "Booking not found.");
            }

            var isAuthorized = booking.UserId == callerId
                || callerRole == UserRole.SuperAdmin
                || booking.Event.OrganiserId == callerId;

            if (!isAuthorized)
            {
                return ServiceResult<BookingDto>.Fail(
                    StatusCodes.Status403Forbidden,
                    "You do not have permission to cancel this booking.");
            }

            if (booking.Status != BookingStatus.Active)
            {
                return ServiceResult<BookingDto>.Fail(
                    StatusCodes.Status400BadRequest,
                    "Booking has already been cancelled.");
            }

            var now = DateTime.UtcNow;
            var ev = booking.Event;

            booking.Status = BookingStatus.Cancelled;
            booking.CancelledAt = now;
            ev.SeatsBooked = Math.Max(0, ev.SeatsBooked - 1);
            ev.UpdatedAt = now;

            _db.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = booking.UserId,
                EventId = ev.Id,
                BookingId = booking.Id,
                Type = NotificationType.EventCancellation,
                Message = $"Your booking for '{ev.Title}' has been cancelled.",
                CreatedAt = now
            });

            // Automatically promote the earliest waitlisted participant if the event is still Published.
            if (ev.Status == EventStatus.Published && ev.SeatsBooked < ev.Capacity)
            {
                var nextInQueue = await _db.WaitlistEntries
                    .Where(w => w.EventId == ev.Id && w.Status == WaitlistStatus.Waiting)
                    .OrderBy(w => w.CreatedAt)
                    .ThenBy(w => w.Id)
                    .FirstOrDefaultAsync();

                if (nextInQueue is not null)
                {
                    var alreadyActive = await _db.Bookings.AnyAsync(
                        b => b.EventId == ev.Id && b.UserId == nextInQueue.UserId && b.Status == BookingStatus.Active);

                    if (!alreadyActive)
                    {
                        nextInQueue.Status = WaitlistStatus.Promoted;
                        nextInQueue.UpdatedAt = now;

                        var promotedBooking = new Booking
                        {
                            Id = Guid.NewGuid(),
                            EventId = ev.Id,
                            UserId = nextInQueue.UserId,
                            Status = BookingStatus.Active,
                            AttendanceStatus = AttendanceStatus.Pending,
                            CreatedAt = now
                        };

                        ev.SeatsBooked += 1;
                        _db.Bookings.Add(promotedBooking);

                        _db.Notifications.Add(new Notification
                        {
                            Id = Guid.NewGuid(),
                            UserId = nextInQueue.UserId,
                            EventId = ev.Id,
                            BookingId = promotedBooking.Id,
                            Type = NotificationType.WaitlistPromoted,
                            Message = $"A seat opened up for '{ev.Title}'. You have been automatically promoted from the waitlist to a confirmed booking.",
                            CreatedAt = now
                        });
                    }
                }
            }

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult<BookingDto>.Ok(ToBookingDto(booking));
        }
        finally
        {
            _writeLock.Semaphore.Release();
        }
    }

    public async Task<ServiceResult<object>> CancelWaitlistEntryAsync(Guid waitlistId, Guid callerId, UserRole callerRole)
    {
        await _writeLock.Semaphore.WaitAsync();
        try
        {
            var entry = await _db.WaitlistEntries
                .Include(w => w.Event)
                .FirstOrDefaultAsync(w => w.Id == waitlistId);

            if (entry is null)
            {
                return ServiceResult<object>.Fail(StatusCodes.Status404NotFound, "Waitlist entry not found.");
            }

            var isAuthorized = entry.UserId == callerId
                || callerRole == UserRole.SuperAdmin
                || (entry.Event is not null && entry.Event.OrganiserId == callerId);

            if (!isAuthorized)
            {
                return ServiceResult<object>.Fail(
                    StatusCodes.Status403Forbidden,
                    "You do not have permission to cancel this waitlist entry.");
            }

            if (entry.Status != WaitlistStatus.Waiting)
            {
                return ServiceResult<object>.Fail(
                    StatusCodes.Status400BadRequest,
                    "Only active waitlist entries can be cancelled.");
            }

            entry.Status = WaitlistStatus.Cancelled;
            entry.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return ServiceResult<object>.Ok(new { message = "Waitlist entry cancelled." });
        }
        finally
        {
            _writeLock.Semaphore.Release();
        }
    }

    public async Task<MyBookingsResponse> GetMyBookingsAsync(Guid userId)
    {
        var bookings = await _db.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Include(b => b.User)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        var waitlistEntries = await _db.WaitlistEntries
            .AsNoTracking()
            .Include(w => w.Event)
            .Include(w => w.User)
            .Where(w => w.UserId == userId)
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync();

        return new MyBookingsResponse
        {
            Bookings = bookings.Select(ToBookingDto).ToList(),
            WaitlistEntries = waitlistEntries.Select(ToWaitlistDto).ToList()
        };
    }

    public async Task<ServiceResult<EventBookingsResponse>> GetEventBookingsAsync(
        Guid eventId,
        Guid callerId,
        UserRole callerRole)
    {
        var ev = await _db.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (ev is null)
        {
            return ServiceResult<EventBookingsResponse>.Fail(StatusCodes.Status404NotFound, "Event not found.");
        }

        if (!EventService.CanManageEvent(ev, callerId, callerRole))
        {
            return ServiceResult<EventBookingsResponse>.Fail(
                StatusCodes.Status403Forbidden,
                "You do not have permission to view participants for this event.");
        }

        var bookings = await _db.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Include(b => b.User)
            .Where(b => b.EventId == eventId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        var waitlistEntries = await _db.WaitlistEntries
            .AsNoTracking()
            .Include(w => w.Event)
            .Include(w => w.User)
            .Where(w => w.EventId == eventId && w.Status == WaitlistStatus.Waiting)
            .OrderBy(w => w.CreatedAt)
            .ToListAsync();

        return ServiceResult<EventBookingsResponse>.Ok(new EventBookingsResponse
        {
            EventId = ev.Id,
            EventTitle = ev.Title,
            Capacity = ev.Capacity,
            SeatsBooked = ev.SeatsBooked,
            Bookings = bookings.Select(ToBookingDto).ToList(),
            WaitlistEntries = waitlistEntries.Select(ToWaitlistDto).ToList()
        });
    }

    public async Task<ServiceResult<BookingDto>> UpdateAttendanceAsync(
        Guid bookingId,
        UpdateAttendanceRequest request,
        Guid callerId,
        UserRole callerRole)
    {
        if (!Enum.TryParse<AttendanceStatus>(request.AttendanceStatus, ignoreCase: true, out var parsedStatus))
        {
            return ServiceResult<BookingDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Invalid attendance status. Allowed values: Pending, Attended, Absent.");
        }

        var booking = await _db.Bookings
            .Include(b => b.Event)
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (booking is null || booking.Event is null)
        {
            return ServiceResult<BookingDto>.Fail(StatusCodes.Status404NotFound, "Booking not found.");
        }

        if (!EventService.CanManageEvent(booking.Event, callerId, callerRole))
        {
            return ServiceResult<BookingDto>.Fail(
                StatusCodes.Status403Forbidden,
                "You do not have permission to update attendance for this event.");
        }

        if (booking.Status != BookingStatus.Active)
        {
            return ServiceResult<BookingDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Attendance can only be updated for active bookings.");
        }

        booking.AttendanceStatus = parsedStatus;
        await _db.SaveChangesAsync();

        return ServiceResult<BookingDto>.Ok(ToBookingDto(booking));
    }

    public static BookingDto ToBookingDto(Booking booking) => new()
    {
        Id = booking.Id,
        EventId = booking.EventId,
        EventTitle = booking.Event?.Title ?? string.Empty,
        EventDate = booking.Event?.Date ?? DateTime.MinValue,
        EventVenue = booking.Event?.Venue ?? string.Empty,
        EventStatus = booking.Event?.Status.ToString() ?? string.Empty,
        UserId = booking.UserId,
        ParticipantName = booking.User?.Name ?? string.Empty,
        ParticipantEmail = booking.User?.Email ?? string.Empty,
        Status = booking.Status.ToString(),
        AttendanceStatus = booking.AttendanceStatus.ToString(),
        CreatedAt = booking.CreatedAt,
        CancelledAt = booking.CancelledAt
    };

    public static WaitlistEntryDto ToWaitlistDto(WaitlistEntry entry) => new()
    {
        Id = entry.Id,
        EventId = entry.EventId,
        EventTitle = entry.Event?.Title ?? string.Empty,
        EventDate = entry.Event?.Date ?? DateTime.MinValue,
        EventVenue = entry.Event?.Venue ?? string.Empty,
        UserId = entry.UserId,
        ParticipantName = entry.User?.Name ?? string.Empty,
        ParticipantEmail = entry.User?.Email ?? string.Empty,
        Status = entry.Status.ToString(),
        CreatedAt = entry.CreatedAt
    };
}
