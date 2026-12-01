using EventManagementSystem.Data;
using EventManagementSystem.Models;
using EventManagementSystem.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Repositories.Implementations
{
    public class NotificationRepository : Repository<Notification>, INotificationRepository
    {
        public NotificationRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<IReadOnlyList<Notification>> GetByUserAsync(
            string userId,
            bool unreadOnly = false,
            CancellationToken cancellationToken = default)
        {
            var query = Context.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == userId);

            if (unreadOnly)
            {
                query = query.Where(n => !n.IsRead);
            }

            return await query
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync(cancellationToken);
        }
    }
}
