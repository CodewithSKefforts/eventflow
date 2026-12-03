namespace EventFlow.Api.Models;

/// <summary>
/// FIFO waitlist entry when an event has reached confirmed seat capacity.
/// </summary>
public class WaitlistEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EventId { get; set; }
    public Event? Event { get; set; }

    public Guid UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public WaitlistStatus Status { get; set; } = WaitlistStatus.Waiting;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
