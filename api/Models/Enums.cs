namespace EventFlow.Api.Models;

public enum UserRole
{
    SuperAdmin,
    Organiser,
    Participant
}

public enum EventStatus
{
    Draft,
    Published,
    Cancelled
}

public enum BookingStatus
{
    Active,
    Cancelled
}

public enum AttendanceStatus
{
    Pending,
    Attended,
    Absent
}

public enum WaitlistStatus
{
    Waiting,
    Promoted,
    Cancelled
}

public enum NotificationType
{
    BookingConfirmation,
    EventReminder,
    EventCancellation,
    WaitlistJoined,
    WaitlistPromoted
}
