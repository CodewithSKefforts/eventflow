using EventFlow.Api.Data;
using EventFlow.Api.DTOs;
using EventFlow.Api.Models;
using EventFlow.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EventFlow.Tests;

public class BookingServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AppDbContext> _options;
    private readonly DatabaseWriteLock _writeLock = new();

    public BookingServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    private AppDbContext CreateContext() => new(_options);

    [Fact]
    public async Task BookEvent_WhenCapacityAvailable_ConfirmsSeatAndCreatesNotification()
    {
        var (organiserId, participantId, eventId) = await SeedScenarioAsync(capacity: 2, status: EventStatus.Published);

        await using var db = CreateContext();
        var service = new BookingService(db, _writeLock);

        var result = await service.BookEventAsync(eventId, participantId);

        Assert.True(result.Success);
        Assert.Equal("Confirmed", result.Data!.Outcome);

        var ev = await db.Events.FindAsync(eventId);
        Assert.Equal(1, ev!.SeatsBooked);

        var notification = await db.Notifications.FirstOrDefaultAsync(n => n.UserId == participantId);
        Assert.NotNull(notification);
        Assert.Equal(NotificationType.BookingConfirmation, notification!.Type);
        Assert.NotEqual(Guid.Empty, organiserId);
    }

    [Fact]
    public async Task BookEvent_DuplicateBooking_IsRejectedWithConflict()
    {
        var (_, participantId, eventId) = await SeedScenarioAsync(capacity: 5, status: EventStatus.Published);

        await using var db = CreateContext();
        var service = new BookingService(db, _writeLock);

        var first = await service.BookEventAsync(eventId, participantId);
        var second = await service.BookEventAsync(eventId, participantId);

        Assert.True(first.Success);
        Assert.False(second.Success);
        Assert.Equal(StatusCodes.Status409Conflict, second.StatusCode);

        var ev = await db.Events.FindAsync(eventId);
        Assert.Equal(1, ev!.SeatsBooked);
    }

    [Fact]
    public async Task BookEvent_DraftOrCancelled_IsRejected()
    {
        var (_, participantId, draftEventId) = await SeedScenarioAsync(capacity: 5, status: EventStatus.Draft);

        await using var db = CreateContext();
        var service = new BookingService(db, _writeLock);

        var result = await service.BookEventAsync(draftEventId, participantId);

        Assert.False(result.Success);
        Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
    }

    [Fact]
    public async Task CancelBooking_WhenWaitlistExists_ReleasesAndAutoPromotesEarliestParticipant()
    {
        var (_, firstUserId, eventId) = await SeedScenarioAsync(capacity: 1, status: EventStatus.Published);
        var secondUserId = await AddParticipantAsync("second@xyzevents.com", "Second User");
        var thirdUserId = await AddParticipantAsync("third@xyzevents.com", "Third User");

        await using var db = CreateContext();
        var service = new BookingService(db, _writeLock);

        var firstBooking = await service.BookEventAsync(eventId, firstUserId);
        var secondWaitlist = await service.BookEventAsync(eventId, secondUserId);
        var thirdWaitlist = await service.BookEventAsync(eventId, thirdUserId);

        Assert.Equal("Confirmed", firstBooking.Data!.Outcome);
        Assert.Equal("Waitlisted", secondWaitlist.Data!.Outcome);
        Assert.Equal("Waitlisted", thirdWaitlist.Data!.Outcome);

        var cancelResult = await service.CancelBookingAsync(
            firstBooking.Data.Booking!.Id,
            firstUserId,
            UserRole.Participant);

        Assert.True(cancelResult.Success);

        var ev = await db.Events.FindAsync(eventId);
        Assert.Equal(1, ev!.SeatsBooked);

        var promotedBooking = await db.Bookings
            .FirstOrDefaultAsync(b => b.EventId == eventId && b.UserId == secondUserId && b.Status == BookingStatus.Active);
        Assert.NotNull(promotedBooking);

        var secondEntry = await db.WaitlistEntries.FirstAsync(w => w.EventId == eventId && w.UserId == secondUserId);
        Assert.Equal(WaitlistStatus.Promoted, secondEntry.Status);

        var thirdEntry = await db.WaitlistEntries.FirstAsync(w => w.EventId == eventId && w.UserId == thirdUserId);
        Assert.Equal(WaitlistStatus.Waiting, thirdEntry.Status);

        var promoNotification = await db.Notifications
            .FirstOrDefaultAsync(n => n.UserId == secondUserId && n.Type == NotificationType.WaitlistPromoted);
        Assert.NotNull(promoNotification);
    }

    [Fact]
    public async Task BookEvent_ConcurrentRequests_NeverExceedCapacity()
    {
        var (_, firstUserId, eventId) = await SeedScenarioAsync(capacity: 3, status: EventStatus.Published);
        var userIds = new List<Guid> { firstUserId };
        for (var i = 1; i < 8; i++)
        {
            userIds.Add(await AddParticipantAsync($"concurrent{i}@xyzevents.com", $"User {i}"));
        }

        var tasks = userIds.Select(async uid =>
        {
            await using var db = CreateContext();
            var service = new BookingService(db, _writeLock);
            return await service.BookEventAsync(eventId, uid);
        });

        var results = await Task.WhenAll(tasks);

        Assert.All(results, r => Assert.True(r.Success));
        Assert.Equal(3, results.Count(r => r.Data!.Outcome == "Confirmed"));
        Assert.Equal(5, results.Count(r => r.Data!.Outcome == "Waitlisted"));

        await using var verifyDb = CreateContext();
        var ev = await verifyDb.Events.FindAsync(eventId);
        Assert.Equal(3, ev!.SeatsBooked);
    }

    [Fact]
    public async Task DeleteEvent_WithActiveBookings_IsBlocked()
    {
        var (organiserId, participantId, eventId) = await SeedScenarioAsync(capacity: 5, status: EventStatus.Published);

        await using var db = CreateContext();
        var bookingService = new BookingService(db, _writeLock);
        var eventService = new EventService(db);

        await bookingService.BookEventAsync(eventId, participantId);
        var deleteResult = await eventService.DeleteEventAsync(eventId, organiserId, UserRole.Organiser);

        Assert.False(deleteResult.Success);
        Assert.Equal(StatusCodes.Status409Conflict, deleteResult.StatusCode);
    }

    private async Task<(Guid OrganiserId, Guid ParticipantId, Guid EventId)> SeedScenarioAsync(int capacity, EventStatus status)
    {
        await using var db = CreateContext();
        var organiser = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Name = "Test Organiser",
            Email = "organiser@test.local",
            UserName = "organiser@test.local",
            Role = UserRole.Organiser
        };
        var participant = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Name = "Test Participant",
            Email = "participant@test.local",
            UserName = "participant@test.local",
            Role = UserRole.Participant
        };
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Concurrency & Booking Test Event",
            Category = "Workshop",
            Date = DateTime.UtcNow.AddDays(10),
            Venue = "Room 101",
            Capacity = capacity,
            SeatsBooked = 0,
            Status = status,
            OrganiserId = organiser.Id
        };

        db.Users.AddRange(organiser, participant);
        db.Events.Add(ev);
        await db.SaveChangesAsync();

        return (organiser.Id, participant.Id, ev.Id);
    }

    private async Task<Guid> AddParticipantAsync(string email, string name)
    {
        await using var db = CreateContext();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Name = name,
            Email = email,
            UserName = email,
            Role = UserRole.Participant
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Id;
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}
