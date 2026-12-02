using EventManagementSystem.Data;
using EventManagementSystem.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Repositories.Implementations
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly AppDbContext _context;

        public UnitOfWork(
            AppDbContext context,
            IEventRepository events,
            IBookingRepository bookings,
            INotificationRepository notifications)
        {
            _context = context;
            Events = events;
            Bookings = bookings;
            Notifications = notifications;
        }

        public IEventRepository Events { get; }

        public IBookingRepository Bookings { get; }

        public INotificationRepository Notifications { get; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default)
        {
            // InMemory provider (unit tests) does not support transactions.
            if (!_context.Database.IsRelational())
            {
                return await action();
            }

            var strategy = _context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
                var result = await action();
                await transaction.CommitAsync(cancellationToken);
                return result;
            });
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}
