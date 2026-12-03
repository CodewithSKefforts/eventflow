using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EventFlow.Api.Models;

/// <summary>
/// Application user stored via ASP.NET Identity with an explicit role field.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    [Required]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Participant;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Event> OrganisedEvents { get; set; } = new List<Event>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<WaitlistEntry> WaitlistEntries { get; set; } = new List<WaitlistEntry>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
