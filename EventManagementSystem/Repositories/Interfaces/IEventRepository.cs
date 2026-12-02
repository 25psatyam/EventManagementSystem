using EventManagementSystem.Models;

namespace EventManagementSystem.Repositories.Interfaces
{
    public interface IEventRepository : IRepository<Event>
    {
        Task<Event?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Loads the event and takes an update lock on its row until the current transaction ends,
        /// so concurrent bookings/cancellations for the same event run one at a time.
        /// </summary>
        Task<Event?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default);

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
