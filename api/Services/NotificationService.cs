using EventFlow.Api.Data;
using EventFlow.Api.DTOs;
using EventFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventFlow.Api.Services;

public class NotificationService
{
    private readonly AppDbContext _db;

    public NotificationService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<NotificationDto>> GetUserNotificationsAsync(Guid userId)
    {
        await EnsureUpcomingEventRemindersAsync(userId);

        var items = await _db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();

        return items.Select(ToDto).ToList();
    }

    public async Task<ServiceResult<NotificationDto>> MarkAsReadAsync(Guid notificationId, Guid userId)
    {
        var notification = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == notificationId);
        if (notification is null)
        {
            return ServiceResult<NotificationDto>.Fail(StatusCodes.Status404NotFound, "Notification not found.");
        }

        if (notification.UserId != userId)
        {
            return ServiceResult<NotificationDto>.Fail(
                StatusCodes.Status403Forbidden,
                "You cannot modify another user's notification.");
        }

        notification.ReadAt ??= DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return ServiceResult<NotificationDto>.Ok(ToDto(notification));
    }

    /// <summary>
    /// Generates an in-app EventReminder notification for upcoming Published events within 7 days (FR-NT-02).
    /// </summary>
    private async Task EnsureUpcomingEventRemindersAsync(Guid userId)
    {
        var now = DateTime.UtcNow;
        var reminderHorizon = now.AddDays(7);

        var upcomingBookings = await _db.Bookings
            .Include(b => b.Event)
            .Where(b =>
                b.UserId == userId &&
                b.Status == BookingStatus.Active &&
                b.Event != null &&
                b.Event.Status == EventStatus.Published &&
                b.Event.Date >= now &&
                b.Event.Date <= reminderHorizon)
            .ToListAsync();

        if (upcomingBookings.Count == 0)
        {
            return;
        }

        var existingReminderBookingIds = await _db.Notifications
            .Where(n => n.UserId == userId && n.Type == NotificationType.EventReminder && n.BookingId != null)
            .Select(n => n.BookingId!.Value)
            .ToListAsync();

        var existingSet = existingReminderBookingIds.ToHashSet();
        var added = false;

        foreach (var booking in upcomingBookings)
        {
            if (existingSet.Contains(booking.Id) || booking.Event is null)
            {
                continue;
            }

            _db.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                EventId = booking.EventId,
                BookingId = booking.Id,
                Type = NotificationType.EventReminder,
                Message = $"Reminder: '{booking.Event.Title}' is scheduled for {booking.Event.Date:yyyy-MM-dd HH:mm} UTC at {booking.Event.Venue}.",
                CreatedAt = now
            });
            added = true;
        }

        if (added)
        {
            await _db.SaveChangesAsync();
        }
    }

    private static NotificationDto ToDto(Notification n) => new()
    {
        Id = n.Id,
        EventId = n.EventId,
        BookingId = n.BookingId,
        Type = n.Type.ToString(),
        Message = n.Message,
        CreatedAt = n.CreatedAt,
        ReadAt = n.ReadAt
    };
}
