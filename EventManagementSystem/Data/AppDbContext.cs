using EventManagementSystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Event> Events => Set<Event>();
        public DbSet<Booking> Bookings => Set<Booking>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Event>(e =>
            {
                e.Property(x => x.Title).IsRequired().HasMaxLength(200);
                e.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.OrganiserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Booking>(b =>
            {
                b.HasOne(x => x.Event)
                    .WithMany(x => x.Bookings)
                    .HasForeignKey(x => x.EventId)
                    .OnDelete(DeleteBehavior.Cascade);

                b.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Ek user ek event ko ek hi baar book kar sake
                b.HasIndex(x => new { x.EventId, x.UserId }).IsUnique();
            });
        }
    }
}
