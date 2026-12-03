namespace EventFlow.Api.DTOs;

public class ReportSummaryDto
{
    public int TotalUsers { get; set; }
    public int TotalEvents { get; set; }
    public int PublishedEvents { get; set; }
    public int TotalActiveBookings { get; set; }
    public int TotalWaitlisted { get; set; }
    public List<EventReportRowDto> Events { get; set; } = new();
}

public class EventReportRowDto
{
    public Guid EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Status { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int SeatsBooked { get; set; }
    public int SeatsRemaining { get; set; }
    public int WaitlistCount { get; set; }
    public int AttendedCount { get; set; }
}

public class AttendanceReportRowDto
{
    public Guid EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public Guid BookingId { get; set; }
    public string ParticipantName { get; set; } = string.Empty;
    public string ParticipantEmail { get; set; } = string.Empty;
    public string BookingStatus { get; set; } = string.Empty;
    public string AttendanceStatus { get; set; } = string.Empty;
    public DateTime BookedAt { get; set; }
}
