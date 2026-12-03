using System.ComponentModel.DataAnnotations;

namespace EventFlow.Api.DTOs;

public class BookingResultDto
{
    public string Outcome { get; set; } = string.Empty; // "Confirmed" or "Waitlisted"
    public string Message { get; set; } = string.Empty;
    public BookingDto? Booking { get; set; }
    public WaitlistEntryDto? WaitlistEntry { get; set; }
}

public class BookingDto
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public string EventVenue { get; set; } = string.Empty;
    public string EventStatus { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string ParticipantName { get; set; } = string.Empty;
    public string ParticipantEmail { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string AttendanceStatus { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
}

public class WaitlistEntryDto
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public string EventVenue { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string ParticipantName { get; set; } = string.Empty;
    public string ParticipantEmail { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class MyBookingsResponse
{
    public List<BookingDto> Bookings { get; set; } = new();
    public List<WaitlistEntryDto> WaitlistEntries { get; set; } = new();
}

public class EventBookingsResponse
{
    public Guid EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int SeatsBooked { get; set; }
    public List<BookingDto> Bookings { get; set; } = new();
    public List<WaitlistEntryDto> WaitlistEntries { get; set; } = new();
}

public class UpdateAttendanceRequest
{
    [Required]
    public string AttendanceStatus { get; set; } = "Pending";
}
