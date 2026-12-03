using EventFlow.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventFlow.Api.Data;

/// <summary>
/// Ensures database schema, Identity roles, Super Admin account, and optional initial demo events exist.
/// </summary>
public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        // Ensure SQLite directory exists when using a nested path such as /home/data/eventflow.db.
        var dbPath = context.Database.GetDbConnection().DataSource;
        if (!string.IsNullOrWhiteSpace(dbPath) && !dbPath.Equals(":memory:", StringComparison.OrdinalIgnoreCase))
        {
            var dir = Path.GetDirectoryName(dbPath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }

        if ((await context.Database.GetPendingMigrationsAsync()).Any())
        {
            await context.Database.MigrateAsync();
        }
        else
        {
            await context.Database.EnsureCreatedAsync();
        }

        foreach (var roleName in Enum.GetNames<UserRole>())
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
            }
        }

        var adminEmail = configuration["Seed:SuperAdminEmail"] ?? "admin@xyzevents.com";
        var adminPassword = configuration["Seed:SuperAdminPassword"] ?? "Admin@12345!";
        var adminName = configuration["Seed:SuperAdminName"] ?? "XYZ Events Super Admin";

        var adminUser = await EnsureUserAsync(userManager, adminEmail, adminPassword, adminName, UserRole.SuperAdmin);

        var seedSampleData = configuration.GetValue("Seed:SampleData", true);
        if (seedSampleData && !await context.Events.AnyAsync())
        {
            var organiserEmail = configuration["Seed:OrganiserEmail"] ?? "organiser@xyzevents.com";
            var organiserPassword = configuration["Seed:OrganiserPassword"] ?? "Organiser@123!";
            var organiser = await EnsureUserAsync(
                userManager,
                organiserEmail,
                organiserPassword,
                "Priya Sharma (Organiser)",
                UserRole.Organiser);

            var participantEmail = configuration["Seed:ParticipantEmail"] ?? "participant@xyzevents.com";
            var participantPassword = configuration["Seed:ParticipantPassword"] ?? "Participant@123!";
            await EnsureUserAsync(
                userManager,
                participantEmail,
                participantPassword,
                "Rahul Verma (Participant)",
                UserRole.Participant);

            var now = DateTime.UtcNow;
            var sampleEvents = new List<Event>
            {
                new()
                {
                    Title = "XYZ Annual Cloud & .NET Summit 2026",
                    Description = "Full-day technical conference covering ASP.NET Core, Azure App Service, and CI/CD best practices.",
                    Category = "Technical Conference",
                    Date = now.AddDays(14),
                    Venue = "Bengaluru Tech Auditorium & Microsoft Teams Live",
                    Capacity = 120,
                    SeatsBooked = 0,
                    Status = EventStatus.Published,
                    OrganiserId = organiser.Id
                },
                new()
                {
                    Title = "Full-Stack Security & JWT Workshop",
                    Description = "Hands-on engineering workshop on ASP.NET Identity, role-based access control, and OWASP API security.",
                    Category = "Workshop",
                    Date = now.AddDays(5),
                    Venue = "Hyderabad Training Hall B",
                    Capacity = 25,
                    SeatsBooked = 0,
                    Status = EventStatus.Published,
                    OrganiserId = organiser.Id
                },
                new()
                {
                    Title = "XYZ Innovation Hackathon",
                    Description = "24-hour internal product engineering hackathon for cross-functional teams.",
                    Category = "Hackathon",
                    Date = now.AddDays(21),
                    Venue = "Pune Innovation Hub",
                    Capacity = 60,
                    SeatsBooked = 0,
                    Status = EventStatus.Published,
                    OrganiserId = adminUser.Id
                },
                new()
                {
                    Title = "Q1 Leadership Townhall (Draft)",
                    Description = "Draft internal planning session pending final schedule confirmation.",
                    Category = "Internal Training",
                    Date = now.AddDays(30),
                    Venue = "Main Boardroom",
                    Capacity = 40,
                    SeatsBooked = 0,
                    Status = EventStatus.Draft,
                    OrganiserId = organiser.Id
                }
            };

            context.Events.AddRange(sampleEvents);
            await context.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string name,
        UserRole role)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            return existing;
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            Name = name,
            Role = role,
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to seed user {email}: {errors}");
        }

        await userManager.AddToRoleAsync(user, role.ToString());
        return user;
    }
}
