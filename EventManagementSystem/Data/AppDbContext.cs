using EventManagementSystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Data
{
    /// <summary>
    /// Entity Framework Core database context integrating ASP.NET Identity and event management entities.
    /// </summary>
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Event> Events => Set<Event>();

        public DbSet<Booking> Bookings => Set<Booking>();

        public DbSet<Notification> Notifications => Set<Notification>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(u => u.FullName).IsRequired().HasMaxLength(120);
                entity.Property(u => u.Department).HasMaxLength(100);
            });

            builder.Entity<Event>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Description).IsRequired().HasMaxLength(4000);
                entity.Property(e => e.Venue).IsRequired().HasMaxLength(250);
                entity.Property(e => e.MeetingLink).HasMaxLength(500);
                entity.Property(e => e.Category).HasConversion<string>().HasMaxLength(32);
                entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);

                entity.HasOne(e => e.Organiser)
                    .WithMany(u => u.OrganizedEvents)
                    .HasForeignKey(e => e.OrganiserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => new { e.Status, e.StartDateTime });
                entity.HasIndex(e => e.OrganiserId);
            });

            builder.Entity<Booking>(entity =>
            {
                entity.HasKey(b => b.Id);
                entity.Property(b => b.Status).HasConversion<string>().HasMaxLength(32);
                entity.Property(b => b.Notes).HasMaxLength(500);

                entity.HasOne(b => b.Event)
                    .WithMany(e => e.Bookings)
                    .HasForeignKey(b => b.EventId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(b => b.Participant)
                    .WithMany(u => u.Bookings)
                    .HasForeignKey(b => b.ParticipantId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(b => new { b.EventId, b.ParticipantId });
                entity.HasIndex(b => new { b.EventId, b.Status, b.WaitlistPosition });
            });

            builder.Entity<Notification>(entity =>
            {
                entity.HasKey(n => n.Id);
                entity.Property(n => n.Type).HasConversion<string>().HasMaxLength(40);
                entity.Property(n => n.Title).IsRequired().HasMaxLength(200);
                entity.Property(n => n.Message).IsRequired().HasMaxLength(1000);

                entity.HasOne(n => n.User)
                    .WithMany(u => u.Notifications)
                    .HasForeignKey(n => n.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(n => n.Event)
                    .WithMany(e => e.Notifications)
                    .HasForeignKey(n => n.EventId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt });
            });
        }
    }
}
