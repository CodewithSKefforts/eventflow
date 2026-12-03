using System.ComponentModel.DataAnnotations;

namespace EventFlow.Api.Models;

/// <summary>
/// In-application notification for confirmations, reminders, cancellations, and waitlist updates.
/// </summary>
public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public Guid? EventId { get; set; }
    public Event? Event { get; set; }

    public Guid? BookingId { get; set; }
    public Booking? Booking { get; set; }

    public NotificationType Type { get; set; }

    [Required]
    [MaxLength(500)]
    public string Message { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
}
