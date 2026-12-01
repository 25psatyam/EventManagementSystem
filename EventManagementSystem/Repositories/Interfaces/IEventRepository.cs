using EventManagementSystem.Models;

namespace EventManagementSystem.Repositories.Interfaces
{
    public interface IEventRepository : IRepository<Event>
    {
        Task<Event?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Event>> GetFilteredAsync(
            string? search,
            EventCategory? category,
            EventStatus? status,
            bool upcomingOnly,
            string? organiserId,
            bool includeUnpublished,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Event>> GetEventsWithBookingsAsync(
            string? organiserId = null,
            CancellationToken cancellationToken = default);
    }
}
