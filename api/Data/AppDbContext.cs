using EventFlow.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EventFlow.Api.Data;

/// <summary>
/// Entity Framework Core database context combining ASP.NET Identity and EventFlow domain tables.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.Role)
                .HasConversion<string>()
                .HasMaxLength(30);
            entity.HasIndex(u => u.Email).IsUnique();
        });

        builder.Entity<Event>(entity =>
        {
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Events_Capacity", "\"Capacity\" >= 1");
                t.HasCheckConstraint("CK_Events_SeatsBooked", "\"SeatsBooked\" >= 0 AND \"SeatsBooked\" <= \"Capacity\"");
            });

            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.HasOne(e => e.Organiser)
                .WithMany(u => u.OrganisedEvents)
                .HasForeignKey(e => e.OrganiserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Booking>(entity =>
        {
            entity.Property(b => b.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(b => b.AttendanceStatus)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.HasOne(b => b.Event)
                .WithMany(e => e.Bookings)
                .HasForeignKey(b => b.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(b => b.User)
                .WithMany(u => u.Bookings)
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Enforce at most one active confirmed booking per user per event.
            entity.HasIndex(b => new { b.EventId, b.UserId })
                .IsUnique()
                .HasFilter("\"Status\" = 'Active'");
        });

        builder.Entity<WaitlistEntry>(entity =>
        {
            entity.Property(w => w.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.HasOne(w => w.Event)
                .WithMany(e => e.WaitlistEntries)
                .HasForeignKey(w => w.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(w => w.User)
                .WithMany(u => u.WaitlistEntries)
                .HasForeignKey(w => w.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Enforce at most one active waiting entry per user per event.
            entity.HasIndex(w => new { w.EventId, w.UserId })
                .IsUnique()
                .HasFilter("\"Status\" = 'Waiting'");
        });

        builder.Entity<Notification>(entity =>
        {
            entity.Property(n => n.Type)
                .HasConversion<string>()
                .HasMaxLength(30);

            entity.HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(n => n.Event)
                .WithMany()
                .HasForeignKey(n => n.EventId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(n => n.Booking)
                .WithMany()
                .HasForeignKey(n => n.BookingId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
