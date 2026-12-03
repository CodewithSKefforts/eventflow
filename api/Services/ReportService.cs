using EventFlow.Api.Data;
using EventFlow.Api.DTOs;
using EventFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventFlow.Api.Services;

public class ReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ReportSummaryDto> GetSummaryAsync(Guid callerId, UserRole callerRole)
    {
        var eventsQuery = _db.Events
            .AsNoTracking()
            .Include(e => e.Bookings)
            .Include(e => e.WaitlistEntries)
            .AsQueryable();

        if (callerRole != UserRole.SuperAdmin)
        {
            eventsQuery = eventsQuery.Where(e => e.OrganiserId == callerId);
        }

        var events = await eventsQuery.OrderBy(e => e.Date).ToListAsync();

        var totalUsers = callerRole == UserRole.SuperAdmin
            ? await _db.Users.CountAsync()
            : events
                .SelectMany(e => e.Bookings.Where(b => b.Status == BookingStatus.Active).Select(b => b.UserId))
                .Distinct()
                .Count();

        var eventRows = events.Select(ev => new EventReportRowDto
        {
            EventId = ev.Id,
            Title = ev.Title,
            Category = ev.Category,
            Date = ev.Date,
            Status = ev.Status.ToString(),
            Capacity = ev.Capacity,
            SeatsBooked = ev.SeatsBooked,
            SeatsRemaining = Math.Max(0, ev.Capacity - ev.SeatsBooked),
            WaitlistCount = ev.WaitlistEntries.Count(w => w.Status == WaitlistStatus.Waiting),
            AttendedCount = ev.Bookings.Count(b => b.Status == BookingStatus.Active && b.AttendanceStatus == AttendanceStatus.Attended)
        }).ToList();

        return new ReportSummaryDto
        {
            TotalUsers = totalUsers,
            TotalEvents = events.Count,
            PublishedEvents = events.Count(e => e.Status == EventStatus.Published),
            TotalActiveBookings = events.Sum(e => e.SeatsBooked),
            TotalWaitlisted = eventRows.Sum(r => r.WaitlistCount),
            Events = eventRows
        };
    }

    public async Task<List<AttendanceReportRowDto>> GetAttendanceReportAsync(
        Guid callerId,
        UserRole callerRole,
        Guid? eventId = null)
    {
        var query = _db.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Include(b => b.User)
            .Where(b => b.Event != null);

        if (callerRole != UserRole.SuperAdmin)
        {
            query = query.Where(b => b.Event!.OrganiserId == callerId);
        }

        if (eventId.HasValue)
        {
            query = query.Where(b => b.EventId == eventId.Value);
        }

        var bookings = await query
            .OrderBy(b => b.Event!.Date)
            .ThenBy(b => b.CreatedAt)
            .ToListAsync();

        return bookings.Select(b => new AttendanceReportRowDto
        {
            EventId = b.EventId,
            EventTitle = b.Event?.Title ?? string.Empty,
            EventDate = b.Event?.Date ?? DateTime.MinValue,
            BookingId = b.Id,
            ParticipantName = b.User?.Name ?? string.Empty,
            ParticipantEmail = b.User?.Email ?? string.Empty,
            BookingStatus = b.Status.ToString(),
            AttendanceStatus = b.AttendanceStatus.ToString(),
            BookedAt = b.CreatedAt
        }).ToList();
    }
}
