using EventManagementSystem.Models;
using EventManagementSystem.Services.Implementations;
using EventManagementSystem.Tests.Helpers;

namespace EventManagementSystem.Tests
{
    public class ReportServiceTests
    {
        [Fact]
        public async Task GetDashboard_ScopesToOrganiserUnlessAdmin()
        {
            using var context = TestHelper.CreateDbContext();
            var org1 = await TestHelper.SeedUserAsync(context, "org-1", "Org 1", "org1@xyz.com");
            var org2 = await TestHelper.SeedUserAsync(context, "org-2", "Org 2", "org2@xyz.com");
            var p1 = await TestHelper.SeedUserAsync(context, "p-1", "Participant", "p1@xyz.com");

            var ev1 = new Event
            {
                Title = "Org1 Event",
                Description = "Desc",
                Category = EventCategory.Training,
                Venue = "Room 1",
                StartDateTime = DateTime.UtcNow.AddDays(2),
                EndDateTime = DateTime.UtcNow.AddDays(2).AddHours(2),
                Capacity = 10,
                Status = EventStatus.Published,
                OrganiserId = org1.Id
            };
            var ev2 = new Event
            {
                Title = "Org2 Event",
                Description = "Desc",
                Category = EventCategory.Hackathon,
                Venue = "Room 2",
                StartDateTime = DateTime.UtcNow.AddDays(3),
                EndDateTime = DateTime.UtcNow.AddDays(3).AddHours(4),
                Capacity = 20,
                Status = EventStatus.Published,
                OrganiserId = org2.Id
            };
            context.Events.AddRange(ev1, ev2);
            await context.SaveChangesAsync();

            context.Bookings.AddRange(
                new Booking { EventId = ev1.Id, ParticipantId = p1.Id, Status = BookingStatus.Attended, CheckedInAt = DateTime.UtcNow },
                new Booking { EventId = ev2.Id, ParticipantId = p1.Id, Status = BookingStatus.Confirmed });
            await context.SaveChangesAsync();

            var reportService = new ReportService(TestHelper.CreateUnitOfWork(context));

            var org1Dashboard = await reportService.GetDashboardAsync(org1.Id, isAdmin: false);
            var adminDashboard = await reportService.GetDashboardAsync(org1.Id, isAdmin: true);

            Assert.True(org1Dashboard.Succeeded);
            Assert.Equal(1, org1Dashboard.Data!.TotalEvents);
            Assert.Equal(1, org1Dashboard.Data.AttendedBookings);
            Assert.Equal(10.0, org1Dashboard.Data.CapacityUtilizationPercent);

            Assert.True(adminDashboard.Succeeded);
            Assert.Equal(2, adminDashboard.Data!.TotalEvents);
            Assert.Equal(2, adminDashboard.Data.TotalBookings);
            Assert.Equal(30, adminDashboard.Data.TotalActiveCapacity);
        }

        [Fact]
        public async Task GetEventAttendance_CalculatesAttendancePercentage()
        {
            using var context = TestHelper.CreateDbContext();
            var org = await TestHelper.SeedUserAsync(context, "org-1", "Org", "org@xyz.com");
            var p1 = await TestHelper.SeedUserAsync(context, "p-1", "P1", "p1@xyz.com");
            var p2 = await TestHelper.SeedUserAsync(context, "p-2", "P2", "p2@xyz.com");

            var ev = new Event
            {
                Title = "Workshop",
                Description = "Desc",
                Category = EventCategory.Workshop,
                Venue = "Lab",
                StartDateTime = DateTime.UtcNow.AddDays(1),
                EndDateTime = DateTime.UtcNow.AddDays(1).AddHours(2),
                Capacity = 5,
                Status = EventStatus.Published,
                OrganiserId = org.Id
            };
            context.Events.Add(ev);
            await context.SaveChangesAsync();

            context.Bookings.AddRange(
                new Booking { EventId = ev.Id, ParticipantId = p1.Id, Status = BookingStatus.Attended, CheckedInAt = DateTime.UtcNow },
                new Booking { EventId = ev.Id, ParticipantId = p2.Id, Status = BookingStatus.Confirmed });
            await context.SaveChangesAsync();

            var reportService = new ReportService(TestHelper.CreateUnitOfWork(context));
            var report = await reportService.GetEventAttendanceAsync(ev.Id, org.Id, isAdmin: false);

            Assert.True(report.Succeeded);
            Assert.Equal(2, report.Data!.ConfirmedCount);
            Assert.Equal(1, report.Data.AttendedCount);
            Assert.Equal(50.0, report.Data.AttendanceRatePercent);
        }
    }
}
