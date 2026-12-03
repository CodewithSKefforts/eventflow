namespace EventFlow.Api.Models;

/// <summary>
/// Confirmed seat booking for a participant on a published event.
/// </summary>
public class Booking
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EventId { get; set; }
    public Event? Event { get; set; }

    public Guid UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Active;

    public AttendanceStatus AttendanceStatus { get; set; } = AttendanceStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CancelledAt { get; set; }
}
