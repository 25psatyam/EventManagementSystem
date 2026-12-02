using EventManagementSystem.Models;

namespace EventManagementSystem.Repositories.Interfaces
{
    public interface IBookingRepository : IRepository<Booking>
    {
        Task<Booking?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);

        Task<int?> GetEventIdAsync(int bookingId, CancellationToken cancellationToken = default);

        Task<Booking?> GetActiveBookingForUserAsync(int eventId, string participantId, CancellationToken cancellationToken = default);

        Task<int> CountConfirmedSeatsAsync(int eventId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Booking>> GetWaitlistedOrderedAsync(int eventId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Booking>> GetByParticipantAsync(string participantId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Booking>> GetByEventAsync(int eventId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Booking>> GetAllWithEventAndParticipantAsync(CancellationToken cancellationToken = default);
    }
}
