using System.ComponentModel.DataAnnotations;

namespace EventFlow.Api.Models;

/// <summary>
/// Event entity managed by an Organiser or Super Admin.
/// </summary>
public class Event
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(80)]
    public string Category { get; set; } = "General";

    public DateTime Date { get; set; }

    [Required]
    [MaxLength(200)]
    public string Venue { get; set; } = string.Empty;

    [Range(1, 100000)]
    public int Capacity { get; set; }

    public int SeatsBooked { get; set; }

    public EventStatus Status { get; set; } = EventStatus.Draft;

    public Guid OrganiserId { get; set; }
    public ApplicationUser? Organiser { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<WaitlistEntry> WaitlistEntries { get; set; } = new List<WaitlistEntry>();
}
