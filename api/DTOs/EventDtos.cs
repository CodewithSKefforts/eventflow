using System.ComponentModel.DataAnnotations;

namespace EventFlow.Api.DTOs;

public class CreateEventRequest
{
    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(80)]
    public string Category { get; set; } = "General";

    [Required]
    public DateTime Date { get; set; }

    [Required]
    [MaxLength(200)]
    public string Venue { get; set; } = string.Empty;

    [Range(1, 100000)]
    public int Capacity { get; set; }
}

public class UpdateEventRequest
{
    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(80)]
    public string Category { get; set; } = "General";

    [Required]
    public DateTime Date { get; set; }

    [Required]
    [MaxLength(200)]
    public string Venue { get; set; } = string.Empty;

    [Range(1, 100000)]
    public int Capacity { get; set; }
}

public class EventDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Venue { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int SeatsBooked { get; set; }
    public int SeatsRemaining { get; set; }
    public int WaitlistCount { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid OrganiserId { get; set; }
    public string OrganiserName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
