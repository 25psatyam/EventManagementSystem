using EventManagementSystem.Data;
using EventManagementSystem.Models;
using EventManagementSystem.Repositories.Implementations;
using EventManagementSystem.Repositories.Interfaces;
using EventManagementSystem.Services.Implementations;
using EventManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace EventManagementSystem.Tests.Helpers
{
    public static class TestHelper
    {
        public static AppDbContext CreateDbContext(string? databaseName = null)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        public static IUnitOfWork CreateUnitOfWork(AppDbContext context)
        {
            return new UnitOfWork(
                context,
                new EventRepository(context),
                new BookingRepository(context),
                new NotificationRepository(context));
        }

        public static INotificationService CreateNotificationService(IUnitOfWork unitOfWork)
        {
            return new NotificationService(unitOfWork, NullLogger<NotificationService>.Instance);
        }

        public static async Task<ApplicationUser> SeedUserAsync(
            AppDbContext context,
            string id,
            string fullName,
            string email,
            string department = "Engineering")
        {
            var user = new ApplicationUser
            {
                Id = id,
                UserName = email,
                Email = email,
                FullName = fullName,
                Department = department,
                EmailConfirmed = true,
                IsActive = true
            };

            context.Users.Add(user);
            await context.SaveChangesAsync();
            return user;
        }

        public static IConfiguration CreateJwtConfiguration(string? key = null)
        {
            var settings = new Dictionary<string, string?>
            {
                ["Jwt:Key"] = key ?? "UnitTestSecretKey_MustBeAtLeast32BytesLong!",
                ["Jwt:Issuer"] = "EventManagementSystem",
                ["Jwt:Audience"] = "EventManagementSystemClient",
                ["Jwt:ExpiryMinutes"] = "60"
            };

            return new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();
        }
    }
}
