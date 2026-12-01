using EventManagementSystem.Common;
using EventManagementSystem.DTOs;
using EventManagementSystem.Models;
using EventManagementSystem.Services.Implementations;
using EventManagementSystem.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Tests
{
    public class EventServiceTests
    {
        [Fact]
        public async Task CreateEvent_EndBeforeStart_ReturnsValidationError()
        {
            using var context = TestHelper.CreateDbContext();
            var organiser = await TestHelper.SeedUserAsync(context, "org-1", "Organiser", "org@xyz.com");
            var uow = TestHelper.CreateUnitOfWork(context);
            var eventService = new EventService(uow, TestHelper.CreateNotificationService(uow));

            var start = DateTime.UtcNow.AddDays(3);
            var result = await eventService.CreateAsync(new CreateEventDto
            {
                Title = "Invalid Event",
                Description = "Bad schedule",
                Venue = "Hall B",
                StartDateTime = start,
                EndDateTime = start.AddHours(-1),
                Capacity = 20
            }, organiser.Id);

            Assert.False(result.Succeeded);
            Assert.Equal(ServiceErrorType.Validation, result.ErrorType);
        }

        [Fact]
        public async Task UpdateEvent_ByNonOwnerOrganiser_ReturnsForbidden()
        {
            using var context = TestHelper.CreateDbContext();
            var org1 = await TestHelper.SeedUserAsync(context, "org-1", "Organiser 1", "org1@xyz.com");
            var org2 = await TestHelper.SeedUserAsync(context, "org-2", "Organiser 2", "org2@xyz.com");
            var uow = TestHelper.CreateUnitOfWork(context);
            var eventService = new EventService(uow, TestHelper.CreateNotificationService(uow));

            var start = DateTime.UtcNow.AddDays(5);
            var created = (await eventService.CreateAsync(new CreateEventDto
            {
                Title = "Org1 Event",
                Description = "Desc",
                Venue = "Room 1",
                StartDateTime = start,
                EndDateTime = start.AddHours(2),
                Capacity = 10
            }, org1.Id)).Data!;

            var updateResult = await eventService.UpdateAsync(created.Id, new UpdateEventDto
            {
                Title = "Tampered",
                Description = "Desc",
                Venue = "Room 1",
                StartDateTime = start,
                EndDateTime = start.AddHours(2),
                Capacity = 10
            }, org2.Id, isAdmin: false);

            Assert.False(updateResult.Succeeded);
            Assert.Equal(ServiceErrorType.Forbidden, updateResult.ErrorType);
        }

        [Fact]
        public async Task UpdateEvent_IncreasingCapacity_PromotesWaitlistedBookings()
        {
            using var context = TestHelper.CreateDbContext();
            var org = await TestHelper.SeedUserAsync(context, "org-1", "Organiser", "org@xyz.com");
            var p1 = await TestHelper.SeedUserAsync(context, "p-1", "P1", "p1@xyz.com");
            var p2 = await TestHelper.SeedUserAsync(context, "p-2", "P2", "p2@xyz.com");

            var uow = TestHelper.CreateUnitOfWork(context);
            var notificationService = TestHelper.CreateNotificationService(uow);
            var eventService = new EventService(uow, notificationService);
            var bookingService = new BookingService(uow, notificationService);

            var start = DateTime.UtcNow.AddDays(4);
            var ev = (await eventService.CreateAsync(new CreateEventDto
            {
                Title = "Expandable Workshop",
                Description = "Seats can grow",
                Category = EventCategory.Workshop,
                Venue = "Room 2",
                StartDateTime = start,
                EndDateTime = start.AddHours(2),
                Capacity = 1,
                PublishImmediately = true
            }, org.Id)).Data!;

            await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, p1.Id);
            var waitlisted = (await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, p2.Id)).Data!;
            Assert.Equal(BookingStatus.Waitlisted, waitlisted.Status);

            var updateResult = await eventService.UpdateAsync(ev.Id, new UpdateEventDto
            {
                Title = ev.Title,
                Description = ev.Description,
                Category = ev.Category,
                Venue = ev.Venue,
                StartDateTime = ev.StartDateTime,
                EndDateTime = ev.EndDateTime,
                Capacity = 2
            }, org.Id, isAdmin: false);

            Assert.True(updateResult.Succeeded);
            Assert.Equal(2, updateResult.Data!.ConfirmedCount);
            Assert.Equal(0, updateResult.Data.WaitlistCount);

            var promotedBooking = await context.Bookings.FindAsync(waitlisted.Id);
            Assert.Equal(BookingStatus.Confirmed, promotedBooking!.Status);
        }

        [Fact]
        public async Task CancelEvent_CancelsActiveBookingsAndNotifiesParticipants()
        {
            using var context = TestHelper.CreateDbContext();
            var org = await TestHelper.SeedUserAsync(context, "org-1", "Organiser", "org@xyz.com");
            var p1 = await TestHelper.SeedUserAsync(context, "p-1", "P1", "p1@xyz.com");

            var uow = TestHelper.CreateUnitOfWork(context);
            var notificationService = TestHelper.CreateNotificationService(uow);
            var eventService = new EventService(uow, notificationService);
            var bookingService = new BookingService(uow, notificationService);

            var start = DateTime.UtcNow.AddDays(6);
            var ev = (await eventService.CreateAsync(new CreateEventDto
            {
                Title = "Conference",
                Description = "Annual",
                Category = EventCategory.Conference,
                Venue = "Main Hall",
                StartDateTime = start,
                EndDateTime = start.AddHours(5),
                Capacity = 10,
                PublishImmediately = true
            }, org.Id)).Data!;

            var booking = (await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, p1.Id)).Data!;

            var cancelResult = await eventService.CancelAsync(ev.Id, org.Id, isAdmin: false);

            Assert.True(cancelResult.Succeeded);
            Assert.Equal(EventStatus.Cancelled, cancelResult.Data!.Status);

            var updatedBooking = await context.Bookings.FindAsync(booking.Id);
            Assert.Equal(BookingStatus.Cancelled, updatedBooking!.Status);

            var alerts = await context.Notifications
                .Where(n => n.UserId == p1.Id && n.Type == NotificationType.CancellationAlert)
                .ToListAsync();
            Assert.Single(alerts);
        }
    }
}
