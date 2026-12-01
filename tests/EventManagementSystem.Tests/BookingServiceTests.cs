using EventManagementSystem.Common;
using EventManagementSystem.DTOs;
using EventManagementSystem.Models;
using EventManagementSystem.Services.Implementations;
using EventManagementSystem.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Tests
{
    public class BookingServiceTests
    {
        [Fact]
        public async Task CreateBooking_WhenCapacityAvailable_ConfirmsAndQueuesNotification()
        {
            using var context = TestHelper.CreateDbContext();
            var organiser = await TestHelper.SeedUserAsync(context, "org-1", "Organiser One", "org1@xyz.com");
            var participant = await TestHelper.SeedUserAsync(context, "part-1", "Participant One", "p1@xyz.com");

            var ev = new Event
            {
                Title = "Cloud Summit",
                Description = "Azure and .NET conference",
                Category = EventCategory.Conference,
                Venue = "Main Auditorium",
                StartDateTime = DateTime.UtcNow.AddDays(5),
                EndDateTime = DateTime.UtcNow.AddDays(5).AddHours(3),
                Capacity = 2,
                Status = EventStatus.Published,
                OrganiserId = organiser.Id
            };
            context.Events.Add(ev);
            await context.SaveChangesAsync();

            var uow = TestHelper.CreateUnitOfWork(context);
            var notificationService = TestHelper.CreateNotificationService(uow);
            var bookingService = new BookingService(uow, notificationService);

            var result = await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, participant.Id);

            Assert.True(result.Succeeded);
            Assert.NotNull(result.Data);
            Assert.Equal(BookingStatus.Confirmed, result.Data!.Status);
            Assert.Null(result.Data.WaitlistPosition);

            var notifications = await context.Notifications.Where(n => n.UserId == participant.Id).ToListAsync();
            Assert.Single(notifications);
            Assert.Equal(NotificationType.BookingConfirmation, notifications[0].Type);
        }

        [Fact]
        public async Task CreateBooking_WhenEventIsFull_AddsToWaitlistWithSequentialPosition()
        {
            using var context = TestHelper.CreateDbContext();
            var organiser = await TestHelper.SeedUserAsync(context, "org-1", "Organiser", "org@xyz.com");
            var p1 = await TestHelper.SeedUserAsync(context, "p-1", "User 1", "u1@xyz.com");
            var p2 = await TestHelper.SeedUserAsync(context, "p-2", "User 2", "u2@xyz.com");
            var p3 = await TestHelper.SeedUserAsync(context, "p-3", "User 3", "u3@xyz.com");

            var ev = new Event
            {
                Title = "Workshop",
                Description = "Hands-on lab",
                Category = EventCategory.Workshop,
                Venue = "Lab A",
                StartDateTime = DateTime.UtcNow.AddDays(3),
                EndDateTime = DateTime.UtcNow.AddDays(3).AddHours(2),
                Capacity = 1,
                Status = EventStatus.Published,
                OrganiserId = organiser.Id
            };
            context.Events.Add(ev);
            await context.SaveChangesAsync();

            var uow = TestHelper.CreateUnitOfWork(context);
            var bookingService = new BookingService(uow, TestHelper.CreateNotificationService(uow));

            var r1 = await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, p1.Id);
            var r2 = await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, p2.Id);
            var r3 = await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, p3.Id);

            Assert.Equal(BookingStatus.Confirmed, r1.Data!.Status);
            Assert.Equal(BookingStatus.Waitlisted, r2.Data!.Status);
            Assert.Equal(1, r2.Data.WaitlistPosition);
            Assert.Equal(BookingStatus.Waitlisted, r3.Data!.Status);
            Assert.Equal(2, r3.Data.WaitlistPosition);
        }

        [Fact]
        public async Task CreateBooking_DuplicateActiveBooking_ReturnsConflict()
        {
            using var context = TestHelper.CreateDbContext();
            var organiser = await TestHelper.SeedUserAsync(context, "org-1", "Organiser", "org@xyz.com");
            var participant = await TestHelper.SeedUserAsync(context, "p-1", "User 1", "u1@xyz.com");

            var ev = new Event
            {
                Title = "Hackathon",
                Description = "24h event",
                Category = EventCategory.Hackathon,
                Venue = "Hall 1",
                StartDateTime = DateTime.UtcNow.AddDays(4),
                EndDateTime = DateTime.UtcNow.AddDays(5),
                Capacity = 50,
                Status = EventStatus.Published,
                OrganiserId = organiser.Id
            };
            context.Events.Add(ev);
            await context.SaveChangesAsync();

            var uow = TestHelper.CreateUnitOfWork(context);
            var bookingService = new BookingService(uow, TestHelper.CreateNotificationService(uow));

            var first = await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, participant.Id);
            var duplicate = await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, participant.Id);

            Assert.True(first.Succeeded);
            Assert.False(duplicate.Succeeded);
            Assert.Equal(ServiceErrorType.Conflict, duplicate.ErrorType);
        }

        [Fact]
        public async Task CreateBooking_DraftEvent_ReturnsValidationError()
        {
            using var context = TestHelper.CreateDbContext();
            var organiser = await TestHelper.SeedUserAsync(context, "org-1", "Organiser", "org@xyz.com");
            var participant = await TestHelper.SeedUserAsync(context, "p-1", "User 1", "u1@xyz.com");

            var ev = new Event
            {
                Title = "Draft Webinar",
                Description = "Not published yet",
                Category = EventCategory.Webinar,
                Venue = "Online",
                IsOnline = true,
                StartDateTime = DateTime.UtcNow.AddDays(2),
                EndDateTime = DateTime.UtcNow.AddDays(2).AddHours(1),
                Capacity = 10,
                Status = EventStatus.Draft,
                OrganiserId = organiser.Id
            };
            context.Events.Add(ev);
            await context.SaveChangesAsync();

            var uow = TestHelper.CreateUnitOfWork(context);
            var bookingService = new BookingService(uow, TestHelper.CreateNotificationService(uow));

            var result = await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, participant.Id);

            Assert.False(result.Succeeded);
            Assert.Equal(ServiceErrorType.Validation, result.ErrorType);
        }

        [Fact]
        public async Task CancelBooking_ConfirmedWithWaitlist_PromotesFirstAndReindexesRemaining()
        {
            using var context = TestHelper.CreateDbContext();
            var organiser = await TestHelper.SeedUserAsync(context, "org-1", "Organiser", "org@xyz.com");
            var p1 = await TestHelper.SeedUserAsync(context, "p-1", "User 1", "u1@xyz.com");
            var p2 = await TestHelper.SeedUserAsync(context, "p-2", "User 2", "u2@xyz.com");
            var p3 = await TestHelper.SeedUserAsync(context, "p-3", "User 3", "u3@xyz.com");

            var ev = new Event
            {
                Title = "Training Session",
                Description = "EF Core Deep Dive",
                Category = EventCategory.Training,
                Venue = "Room 101",
                StartDateTime = DateTime.UtcNow.AddDays(7),
                EndDateTime = DateTime.UtcNow.AddDays(7).AddHours(4),
                Capacity = 1,
                Status = EventStatus.Published,
                OrganiserId = organiser.Id
            };
            context.Events.Add(ev);
            await context.SaveChangesAsync();

            var uow = TestHelper.CreateUnitOfWork(context);
            var bookingService = new BookingService(uow, TestHelper.CreateNotificationService(uow));

            var b1 = (await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, p1.Id)).Data!;
            var b2 = (await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, p2.Id)).Data!;
            var b3 = (await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, p3.Id)).Data!;

            var cancelResult = await bookingService.CancelBookingAsync(b1.Id, p1.Id, isAdmin: false, isOrganiser: false);

            Assert.True(cancelResult.Succeeded);
            Assert.Equal(BookingStatus.Cancelled, cancelResult.Data!.Status);

            var updatedB2 = await context.Bookings.FindAsync(b2.Id);
            var updatedB3 = await context.Bookings.FindAsync(b3.Id);

            Assert.Equal(BookingStatus.Confirmed, updatedB2!.Status);
            Assert.Null(updatedB2.WaitlistPosition);
            Assert.Equal(BookingStatus.Waitlisted, updatedB3!.Status);
            Assert.Equal(1, updatedB3.WaitlistPosition);

            var promotedNotification = await context.Notifications
                .FirstOrDefaultAsync(n => n.UserId == p2.Id && n.Type == NotificationType.WaitlistPromoted);
            Assert.NotNull(promotedNotification);
        }

        [Fact]
        public async Task CancelBooking_ByDifferentParticipant_ReturnsForbidden()
        {
            using var context = TestHelper.CreateDbContext();
            var organiser = await TestHelper.SeedUserAsync(context, "org-1", "Organiser", "org@xyz.com");
            var p1 = await TestHelper.SeedUserAsync(context, "p-1", "User 1", "u1@xyz.com");
            var p2 = await TestHelper.SeedUserAsync(context, "p-2", "User 2", "u2@xyz.com");

            var ev = new Event
            {
                Title = "Cultural Night",
                Description = "Annual meet",
                Category = EventCategory.Cultural,
                Venue = "Atrium",
                StartDateTime = DateTime.UtcNow.AddDays(10),
                EndDateTime = DateTime.UtcNow.AddDays(10).AddHours(3),
                Capacity = 20,
                Status = EventStatus.Published,
                OrganiserId = organiser.Id
            };
            context.Events.Add(ev);
            await context.SaveChangesAsync();

            var uow = TestHelper.CreateUnitOfWork(context);
            var bookingService = new BookingService(uow, TestHelper.CreateNotificationService(uow));
            var b1 = (await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, p1.Id)).Data!;

            var result = await bookingService.CancelBookingAsync(b1.Id, p2.Id, isAdmin: false, isOrganiser: false);

            Assert.False(result.Succeeded);
            Assert.Equal(ServiceErrorType.Forbidden, result.ErrorType);
        }

        [Fact]
        public async Task MarkAttended_ByOrganiser_UpdatesBookingStatusAndTimestamp()
        {
            using var context = TestHelper.CreateDbContext();
            var organiser = await TestHelper.SeedUserAsync(context, "org-1", "Organiser", "org@xyz.com");
            var participant = await TestHelper.SeedUserAsync(context, "p-1", "User 1", "u1@xyz.com");

            var ev = new Event
            {
                Title = "Tech Talk",
                Description = "Clean Architecture",
                Category = EventCategory.Workshop,
                Venue = "Room 5",
                StartDateTime = DateTime.UtcNow.AddDays(1),
                EndDateTime = DateTime.UtcNow.AddDays(1).AddHours(2),
                Capacity = 10,
                Status = EventStatus.Published,
                OrganiserId = organiser.Id
            };
            context.Events.Add(ev);
            await context.SaveChangesAsync();

            var uow = TestHelper.CreateUnitOfWork(context);
            var bookingService = new BookingService(uow, TestHelper.CreateNotificationService(uow));
            var booking = (await bookingService.CreateBookingAsync(new CreateBookingDto { EventId = ev.Id }, participant.Id)).Data!;

            var attendResult = await bookingService.MarkAttendedAsync(booking.Id, organiser.Id, isAdmin: false);

            Assert.True(attendResult.Succeeded);
            Assert.Equal(BookingStatus.Attended, attendResult.Data!.Status);
            Assert.NotNull(attendResult.Data.CheckedInAt);
        }
    }
}
