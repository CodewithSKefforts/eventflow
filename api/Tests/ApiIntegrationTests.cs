using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventFlow.Api.DTOs;

namespace EventFlow.Tests;

public class ApiIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public ApiIntegrationTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task FullEndToEnd_RoleEnforcement_EventLifecycle_Booking_And_Reports()
    {
        var client = _factory.CreateClient();

        // TC-01: Public registration assigns Participant role.
        var participantAuth = await RegisterAsync(client, "Alice Participant", "alice@xyzevents.com", "Pass1234");
        Assert.Equal("Participant", participantAuth.User.Role);

        var bobAuth = await RegisterAsync(client, "Bob Participant", "bob@xyzevents.com", "Pass1234");

        // TC-02: Participant cannot create events or access admin users.
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", participantAuth.Token);
        var forbiddenCreate = await client.PostAsJsonAsync("/api/events", new CreateEventRequest
        {
            Title = "Unauthorized Event",
            Category = "Webinar",
            Date = DateTime.UtcNow.AddDays(5),
            Venue = "Online",
            Capacity = 10
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreate.StatusCode);

        var forbiddenUsers = await client.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenUsers.StatusCode);

        // Login as seeded Super Admin and promote a registered user to Organiser.
        var adminAuth = await LoginAsync(client, "admin@xyzevents.com", "Admin@12345!");
        var organiserSeed = await RegisterAsync(client, "Organiser One", "org1@xyzevents.com", "Pass1234");
        var organiserTwoSeed = await RegisterAsync(client, "Organiser Two", "org2@xyzevents.com", "Pass1234");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.Token);
        var roleResp = await client.PutAsJsonAsync($"/api/users/{organiserSeed.User.Id}/role", new UpdateUserRoleRequest
        {
            Role = "Organiser"
        });
        Assert.Equal(HttpStatusCode.OK, roleResp.StatusCode);

        await client.PutAsJsonAsync($"/api/users/{organiserTwoSeed.User.Id}/role", new UpdateUserRoleRequest
        {
            Role = "Organiser"
        });

        // Re-login as Organiser One to obtain updated role JWT.
        var org1Auth = await LoginAsync(client, "org1@xyzevents.com", "Pass1234");
        var org2Auth = await LoginAsync(client, "org2@xyzevents.com", "Pass1234");
        Assert.Equal("Organiser", org1Auth.User.Role);

        // TC-03: Organiser creates Draft event.
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", org1Auth.Token);
        var createResp = await client.PostAsJsonAsync("/api/events", new CreateEventRequest
        {
            Title = "API Security Workshop",
            Description = "Deep dive into JWT and Identity",
            Category = "Workshop",
            Date = DateTime.UtcNow.AddDays(7),
            Venue = "Hall A",
            Capacity = 1
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var createdEvent = await createResp.Content.ReadFromJsonAsync<EventDto>();
        Assert.Equal("Draft", createdEvent!.Status);

        // TC-04: Draft event is hidden from public listing.
        client.DefaultRequestHeaders.Authorization = null;
        var publicEventsBefore = await client.GetFromJsonAsync<List<EventDto>>("/api/events");
        Assert.DoesNotContain(publicEventsBefore!, e => e.Id == createdEvent.Id);

        // TC-10: Another organiser cannot edit Organiser One's event.
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", org2Auth.Token);
        var forbiddenEdit = await client.PutAsJsonAsync($"/api/events/{createdEvent.Id}", new UpdateEventRequest
        {
            Title = "Hijacked Event",
            Category = "Workshop",
            Date = DateTime.UtcNow.AddDays(8),
            Venue = "Hall B",
            Capacity = 2
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenEdit.StatusCode);

        // Publish event as Organiser One.
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", org1Auth.Token);
        var publishResp = await client.PostAsync($"/api/events/{createdEvent.Id}/publish", null);
        Assert.Equal(HttpStatusCode.OK, publishResp.StatusCode);

        // TC-05: Alice books the only seat.
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", participantAuth.Token);
        var aliceBookResp = await client.PostAsync($"/api/events/{createdEvent.Id}/bookings", null);
        Assert.Equal(HttpStatusCode.Created, aliceBookResp.StatusCode);
        var aliceBooking = await aliceBookResp.Content.ReadFromJsonAsync<BookingResultDto>();
        Assert.Equal("Confirmed", aliceBooking!.Outcome);

        // TC-09: Bob cannot cancel Alice's booking.
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bobAuth.Token);
        var forbiddenCancel = await client.DeleteAsync($"/api/bookings/{aliceBooking.Booking!.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCancel.StatusCode);

        // TC-12: Organiser dashboard summary reflects 1 active booking.
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", org1Auth.Token);
        var summary = await client.GetFromJsonAsync<ReportSummaryDto>("/api/reports/summary");
        Assert.Equal(1, summary!.TotalActiveBookings);

        // Controlled password reset flow.
        client.DefaultRequestHeaders.Authorization = null;
        var forgotResp = await client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest
        {
            Email = "alice@xyzevents.com"
        });
        Assert.Equal(HttpStatusCode.OK, forgotResp.StatusCode);
        var forgotBody = await forgotResp.Content.ReadFromJsonAsync<ForgotPasswordResponse>();
        Assert.False(string.IsNullOrWhiteSpace(forgotBody!.ResetToken));

        var resetResp = await client.PostAsJsonAsync("/api/auth/reset-password", new ResetPasswordRequest
        {
            Email = "alice@xyzevents.com",
            Token = forgotBody.ResetToken!,
            NewPassword = "NewPass1234"
        });
        Assert.Equal(HttpStatusCode.OK, resetResp.StatusCode);

        var aliceNewLogin = await LoginAsync(client, "alice@xyzevents.com", "NewPass1234");
        Assert.Equal("alice@xyzevents.com", aliceNewLogin.User.Email);
    }

    private static async Task<AuthResponse> RegisterAsync(HttpClient client, string name, string email, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Name = name,
            Email = email,
            Password = password
        });
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    private static async Task<AuthResponse> LoginAsync(HttpClient client, string email, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = email,
            Password = password
        });
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<AuthResponse>())!;
    }
}
