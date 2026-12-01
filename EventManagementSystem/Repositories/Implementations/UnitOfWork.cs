using EventManagementSystem.Data;
using EventManagementSystem.Repositories.Interfaces;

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

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}
