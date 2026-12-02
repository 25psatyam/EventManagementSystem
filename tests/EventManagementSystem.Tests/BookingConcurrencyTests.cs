using EventManagementSystem.DTOs;
using EventManagementSystem.Data;
using EventManagementSystem.Models;
using EventManagementSystem.Services.Implementations;
using EventManagementSystem.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Tests
{
    /// <summary>
    /// Real SQL Server concurrency tests (InMemory cannot test locking).
    /// Runs only when env var EMS_TEST_CONNECTION is set, e.g.
    /// Server=.\SQLEXPRESS;Database=EMS_RaceTest;Trusted_Connection=True;TrustServerCertificate=True
    /// The database is created and dropped by the test, so use a throw-away name.
    /// </summary>
    public class BookingConcurrencyTests
    {
        private static readonly string? ConnectionString =
            Environment.GetEnvironmentVariable("EMS_TEST_CONNECTION");

        private static AppDbContext NewContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(ConnectionString!)
                .Options;
            return new AppDbContext(options);
        }

        private static BookingService NewService(AppDbContext context)
        {
            var uow = TestHelper.CreateUnitOfWork(context);
            return new BookingService(uow, TestHelper.CreateNotificationService(uow));
        }

        [Fact]
        public async Task ConcurrentBookings_ForLastSeat_ConfirmExactlyOne()
        {
            if (string.IsNullOrWhiteSpace(ConnectionString))
            {
                return; // skipped: no SQL Server configured
            }

            const int users = 10;
            const int capacity = 1;

            await using (var setup = NewContext())
            {
                await setup.Database.EnsureDeletedAsync();
                await setup.Database.EnsureCreatedAsync();

                await TestHelper.SeedUserAsync(setup, "org", "Organiser", "org@xyz.com");
                for (var i = 0; i < users; i++)
                {
                    await TestHelper.SeedUserAsync(setup, $"u{i}", $"User {i}", $"u{i}@xyz.com");
                }

                setup.Events.Add(new Event
                {
                    Title = "Race Test",
                    Description = "Last seat",
                    Venue = "Room 1",
                    StartDateTime = DateTime.UtcNow.AddDays(2),
                    EndDateTime = DateTime.UtcNow.AddDays(2).AddHours(2),
                    Capacity = capacity,
                    Status = EventStatus.Published,
                    OrganiserId = "org"
                });
                await setup.SaveChangesAsync();
            }

            try
            {
                int eventId;
                await using (var lookup = NewContext())
                {
                    eventId = await lookup.Events.Select(e => e.Id).FirstAsync();
                }

                // Every request gets its own DbContext, like separate HTTP requests.
                var start = new TaskCompletionSource();
                var tasks = Enumerable.Range(0, users).Select(async i =>
                {
                    await using var ctx = NewContext();
                    var service = NewService(ctx);
                    await start.Task; // release all at once
                    return await service.CreateBookingAsync(new CreateBookingDto { EventId = eventId }, $"u{i}");
                }).ToList();

                start.SetResult();
                var results = await Task.WhenAll(tasks);

                Assert.All(results, r => Assert.True(r.Succeeded));

                await using var verify = NewContext();
                var bookings = await verify.Bookings.Where(b => b.EventId == eventId).ToListAsync();

                Assert.Equal(capacity, bookings.Count(b => b.Status == BookingStatus.Confirmed));
                var waitlist = bookings.Where(b => b.Status == BookingStatus.Waitlisted)
                    .Select(b => b.WaitlistPosition!.Value).OrderBy(x => x).ToList();
                Assert.Equal(Enumerable.Range(1, users - capacity), waitlist); // 1..9, no duplicates
            }
            finally
            {
                await using var cleanup = NewContext();
                await cleanup.Database.EnsureDeletedAsync();
            }
        }
    }
}
