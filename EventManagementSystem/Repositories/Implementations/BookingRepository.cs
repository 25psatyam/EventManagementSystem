using EventManagementSystem.Data;
using EventManagementSystem.Models;
using EventManagementSystem.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Repositories.Implementations
{
    public class BookingRepository : Repository<Booking>, IBookingRepository
    {
        public BookingRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<int?> GetEventIdAsync(int bookingId, CancellationToken cancellationToken = default)
        {
            return await Context.Bookings
                .AsNoTracking()
                .Where(b => b.Id == bookingId)
                .Select(b => (int?)b.EventId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<Booking?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
        {
            return await Context.Bookings
                .Include(b => b.Event)
                    .ThenInclude(e => e!.Organiser)
                .Include(b => b.Participant)
                .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        }

        public async Task<Booking?> GetActiveBookingForUserAsync(
            int eventId,
            string participantId,
            CancellationToken cancellationToken = default)
        {
            return await Context.Bookings
                .FirstOrDefaultAsync(
                    b => b.EventId == eventId
                         && b.ParticipantId == participantId
                         && b.Status != BookingStatus.Cancelled,
                    cancellationToken);
        }

        public async Task<int> CountConfirmedSeatsAsync(int eventId, CancellationToken cancellationToken = default)
        {
            return await Context.Bookings
                .CountAsync(
                    b => b.EventId == eventId
                         && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Attended),
                    cancellationToken);
        }

        public async Task<IReadOnlyList<Booking>> GetWaitlistedOrderedAsync(
            int eventId,
            CancellationToken cancellationToken = default)
        {
            return await Context.Bookings
                .Include(b => b.Participant)
                .Where(b => b.EventId == eventId && b.Status == BookingStatus.Waitlisted)
                .OrderBy(b => b.WaitlistPosition ?? int.MaxValue)
                .ThenBy(b => b.BookedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Booking>> GetByParticipantAsync(
            string participantId,
            CancellationToken cancellationToken = default)
        {
            return await Context.Bookings
                .AsNoTracking()
                .Include(b => b.Event)
                .Include(b => b.Participant)
                .Where(b => b.ParticipantId == participantId)
                .OrderByDescending(b => b.BookedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Booking>> GetByEventAsync(
            int eventId,
            CancellationToken cancellationToken = default)
        {
            return await Context.Bookings
                .AsNoTracking()
                .Include(b => b.Event)
                .Include(b => b.Participant)
                .Where(b => b.EventId == eventId)
                .OrderBy(b => b.Status)
                .ThenBy(b => b.WaitlistPosition ?? int.MaxValue)
                .ThenBy(b => b.BookedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Booking>> GetAllWithEventAndParticipantAsync(
            CancellationToken cancellationToken = default)
        {
            return await Context.Bookings
                .AsNoTracking()
                .Include(b => b.Event)
                .Include(b => b.Participant)
                .ToListAsync(cancellationToken);
        }
    }
}
