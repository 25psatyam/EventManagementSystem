using EventManagementSystem.Data;
using EventManagementSystem.Models;
using EventManagementSystem.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Repositories.Implementations
{
    public class EventRepository : Repository<Event>, IEventRepository
    {
        public EventRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<Event?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default)
        {
            if (!Context.Database.IsRelational())
            {
                return await Context.Events.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
            }

            // UPDLOCK is held until the surrounding transaction commits/rolls back.
            var rows = await Context.Events
                .FromSqlInterpolated($"SELECT * FROM Events WITH (UPDLOCK, ROWLOCK) WHERE Id = {id}")
                .ToListAsync(cancellationToken);
            return rows.FirstOrDefault();
        }

        public async Task<Event?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
        {
            return await Context.Events
                .Include(e => e.Organiser)
                .Include(e => e.Bookings)
                    .ThenInclude(b => b.Participant)
                .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        }

        public async Task<IReadOnlyList<Event>> GetFilteredAsync(
            string? search,
            EventCategory? category,
            EventStatus? status,
            bool upcomingOnly,
            string? organiserId,
            bool includeUnpublished,
            CancellationToken cancellationToken = default)
        {
            var query = Context.Events
                .AsNoTracking()
                .Include(e => e.Organiser)
                .Include(e => e.Bookings)
                .AsQueryable();

            if (!includeUnpublished)
            {
                query = query.Where(e => e.Status == EventStatus.Published);
            }
            else if (status.HasValue)
            {
                query = query.Where(e => e.Status == status.Value);
            }

            if (category.HasValue)
            {
                query = query.Where(e => e.Category == category.Value);
            }

            if (!string.IsNullOrWhiteSpace(organiserId))
            {
                query = query.Where(e => e.OrganiserId == organiserId);
            }

            if (upcomingOnly)
            {
                var now = DateTime.UtcNow;
                query = query.Where(e => e.EndDateTime >= now);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(e =>
                    e.Title.ToLower().Contains(term) ||
                    e.Description.ToLower().Contains(term) ||
                    e.Venue.ToLower().Contains(term));
            }

            return await query
                .OrderBy(e => e.StartDateTime)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Event>> GetEventsWithBookingsAsync(
            string? organiserId = null,
            CancellationToken cancellationToken = default)
        {
            var query = Context.Events
                .AsNoTracking()
                .Include(e => e.Organiser)
                .Include(e => e.Bookings)
                    .ThenInclude(b => b.Participant)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(organiserId))
            {
                query = query.Where(e => e.OrganiserId == organiserId);
            }

            return await query
                .OrderByDescending(e => e.StartDateTime)
                .ToListAsync(cancellationToken);
        }
    }
}
