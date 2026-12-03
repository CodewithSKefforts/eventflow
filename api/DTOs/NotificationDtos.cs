namespace EventFlow.Api.DTOs;

public class NotificationDto
{
    public Guid Id { get; set; }
    public Guid? EventId { get; set; }
    public Guid? BookingId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
}
