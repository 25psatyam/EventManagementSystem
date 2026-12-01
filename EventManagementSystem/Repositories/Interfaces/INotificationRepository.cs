using EventManagementSystem.Models;

namespace EventManagementSystem.Repositories.Interfaces
{
    public interface INotificationRepository : IRepository<Notification>
    {
        Task<IReadOnlyList<Notification>> GetByUserAsync(string userId, bool unreadOnly = false, CancellationToken cancellationToken = default);
    }
}
