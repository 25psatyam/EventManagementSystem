
using EventManagementSystem.Common;
using EventManagementSystem.DTOs;
using EventManagementSystem.Models;
using EventManagementSystem.Repositories.Interfaces;
using EventManagementSystem.Services.Interfaces;

namespace EventManagementSystem.Services.Implementations
{
    public class EventService : IEventService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationService _notificationService;

        public EventService(IUnitOfWork unitOfWork, INotificationService notificationService)
        {
            _unitOfWork = unitOfWork;
            _notificationService = notificationService;
        }

        public async Task<ServiceResult<IReadOnlyList<EventResponseDto>>> GetEventsAsync(
            string? search,
            EventCategory? category,
            EventStatus? status,
            bool upcomingOnly,
            string? requesterId,
            bool isAdminOrOrganiser,
            bool myEventsOnly,
            CancellationToken cancellationToken = default)
        {
            var organiserFilter = myEventsOnly ? requesterId : null;
            var includeUnpublished = isAdminOrOrganiser;

            var events = await _unitOfWork.Events.GetFilteredAsync(
                search,
                category,
                status,
                upcomingOnly,
                organiserFilter,
                includeUnpublished,
                cancellationToken);

            // Organisers should not see other organisers' Draft events unless Admin
            var visibleEvents = events.Where(e =>
                e.Status == EventStatus.Published
                || isAdminOrOrganiser && (e.OrganiserId == requesterId || organiserFilter is null && e.Status != EventStatus.Draft))
                .ToList();

            if (isAdminOrOrganiser && myEventsOnly)
            {
                visibleEvents = events.ToList();
            }

            return ServiceResult<IReadOnlyList<EventResponseDto>>.Ok(visibleEvents.Select(MapDto).ToList());
        }

        public async Task<ServiceResult<EventResponseDto>> GetByIdAsync(
            int id,
            string? requesterId,
            bool isAdminOrOrganiser,
            CancellationToken cancellationToken = default)
        {
            var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(id, cancellationToken);
            if (ev is null)
            {
                return ServiceResult<EventResponseDto>.Fail("Event not found.", ServiceErrorType.NotFound);
            }

            if (ev.Status == EventStatus.Draft && !(isAdminOrOrganiser && ev.OrganiserId == requesterId))
            {
                // Admins can still view drafts if caller passes isAdminOrOrganiser; handle non-owner draft hiding cleanly
                if (!isAdminOrOrganiser)
                {
                    return ServiceResult<EventResponseDto>.Fail("Event not found.", ServiceErrorType.NotFound);
                }
            }

            return ServiceResult<EventResponseDto>.Ok(MapDto(ev));
        }

        public async Task<ServiceResult<EventResponseDto>> CreateAsync(
            CreateEventDto dto,
            string organiserId,
            CancellationToken cancellationToken = default)
        {
            if (dto.EndDateTime <= dto.StartDateTime)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    "Event end date/time must be after start date/time.",
                    ServiceErrorType.Validation);
            }

            var ev = new Event
            {
                Title = dto.Title.Trim(),
                Description = dto.Description.Trim(),
                Category = dto.Category,
                Venue = dto.Venue.Trim(),
                IsOnline = dto.IsOnline,
                MeetingLink = dto.MeetingLink?.Trim(),
                StartDateTime = dto.StartDateTime,
                EndDateTime = dto.EndDateTime,
                Capacity = dto.Capacity,
                Status = dto.PublishImmediately ? EventStatus.Published : EventStatus.Draft,
                OrganiserId = organiserId,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Events.AddAsync(ev, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var created = await _unitOfWork.Events.GetByIdWithDetailsAsync(ev.Id, cancellationToken) ?? ev;
            return ServiceResult<EventResponseDto>.Ok(MapDto(created));
        }

        public async Task<ServiceResult<EventResponseDto>> UpdateAsync(
            int id,
            UpdateEventDto dto,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(id, cancellationToken);
            if (ev is null)
            {
                return ServiceResult<EventResponseDto>.Fail("Event not found.", ServiceErrorType.NotFound);
            }

            if (!isAdmin && ev.OrganiserId != requesterId)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    "You can only edit events you created.",
                    ServiceErrorType.Forbidden);
            }

            if (ev.Status is EventStatus.Cancelled or EventStatus.Completed)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    $"Cannot edit an event that is {ev.Status}.",
                    ServiceErrorType.Validation);
            }

            if (dto.EndDateTime <= dto.StartDateTime)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    "Event end date/time must be after start date/time.",
                    ServiceErrorType.Validation);
            }

            var confirmedCount = ev.Bookings.Count(b =>
                b.Status is BookingStatus.Confirmed or BookingStatus.Attended);

            if (dto.Capacity < confirmedCount)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    $"Capacity cannot be reduced below currently confirmed bookings ({confirmedCount}).",
                    ServiceErrorType.Validation);
            }

            ev.Title = dto.Title.Trim();
            ev.Description = dto.Description.Trim();
            ev.Category = dto.Category;
            ev.Venue = dto.Venue.Trim();
            ev.IsOnline = dto.IsOnline;
            ev.MeetingLink = dto.MeetingLink?.Trim();
            ev.StartDateTime = dto.StartDateTime;
            ev.EndDateTime = dto.EndDateTime;
            ev.Capacity = dto.Capacity;
            ev.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Events.Update(ev);

            // If capacity increased on a published event, promote waitlisted bookings in FIFO order
            if (ev.Status == EventStatus.Published && ev.Capacity > confirmedCount)
            {
                var openSlots = ev.Capacity - confirmedCount;
                var waitlisted = await _unitOfWork.Bookings.GetWaitlistedOrderedAsync(ev.Id, cancellationToken);
                var toPromote = waitlisted.Take(openSlots).ToList();

                foreach (var promoted in toPromote)
                {
                    promoted.Status = BookingStatus.Confirmed;
                    promoted.WaitlistPosition = null;
                    _unitOfWork.Bookings.Update(promoted);

                    await _notificationService.QueueAsync(
                        promoted.ParticipantId,
                        ev.Id,
                        NotificationType.WaitlistPromoted,
                        $"Seat Confirmed: {ev.Title}",
                        $"Additional capacity opened up for '{ev.Title}'. Your waitlisted booking is now confirmed!",
                        cancellationToken);
                }

                var remaining = waitlisted.Skip(openSlots).ToList();
                for (var i = 0; i < remaining.Count; i++)
                {
                    remaining[i].WaitlistPosition = i + 1;
                    _unitOfWork.Bookings.Update(remaining[i]);
                }
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            var updated = await _unitOfWork.Events.GetByIdWithDetailsAsync(ev.Id, cancellationToken) ?? ev;
            return ServiceResult<EventResponseDto>.Ok(MapDto(updated));
        }

        public async Task<ServiceResult<bool>> DeleteAsync(
            int id,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(id, cancellationToken);
            if (ev is null)
            {
                return ServiceResult<bool>.Fail("Event not found.", ServiceErrorType.NotFound);
            }

            if (!isAdmin && ev.OrganiserId != requesterId)
            {
                return ServiceResult<bool>.Fail(
                    "You can only delete events you created.",
                    ServiceErrorType.Forbidden);
            }

            var hasActiveBookings = ev.Bookings.Any(b =>
                b.Status is BookingStatus.Confirmed or BookingStatus.Waitlisted or BookingStatus.Attended);

            if (hasActiveBookings)
            {
                return ServiceResult<bool>.Fail(
                    "Cannot delete an event with active or attended bookings. Cancel the event instead so participants are notified.",
                    ServiceErrorType.Conflict);
            }

            _unitOfWork.Events.Remove(ev);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult<bool>.Ok(true);
        }

        public async Task<ServiceResult<EventResponseDto>> PublishAsync(
            int id,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(id, cancellationToken);
            if (ev is null)
            {
                return ServiceResult<EventResponseDto>.Fail("Event not found.", ServiceErrorType.NotFound);
            }

            if (!isAdmin && ev.OrganiserId != requesterId)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    "You can only publish events you created.",
                    ServiceErrorType.Forbidden);
            }

            if (ev.Status != EventStatus.Draft)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    $"Only Draft events can be published. Current status is {ev.Status}.",
                    ServiceErrorType.Validation);
            }

            if (ev.EndDateTime <= DateTime.UtcNow)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    "Cannot publish an event whose end date/time is already in the past.",
                    ServiceErrorType.Validation);
            }

            ev.Status = EventStatus.Published;
            ev.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.Events.Update(ev);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<EventResponseDto>.Ok(MapDto(ev));
        }

        // Unpublish: Published event ko wapas Draft banata hai
        public async Task<ServiceResult<EventResponseDto>> UnpublishAsync(
            int id,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(id, cancellationToken);

            if (ev is null)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    "Event not found.",
                    ServiceErrorType.NotFound);
            }

            if (!isAdmin && ev.OrganiserId != requesterId)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    "You can only unpublish events you created.",
                    ServiceErrorType.Forbidden);
            }

            if (ev.Status != EventStatus.Published)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    $"Only Published events can be unpublished. Current status is {ev.Status}.",
                    ServiceErrorType.Validation);
            }

            var hasActiveBookings = ev.Bookings.Any(b =>
                b.Status is BookingStatus.Confirmed or BookingStatus.Waitlisted);

            if (hasActiveBookings)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    "Cannot unpublish an event with confirmed or waitlisted bookings. Cancel the event if participants need to be notified.",
                    ServiceErrorType.Conflict);
            }

            ev.Status = EventStatus.Draft;
            ev.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Events.Update(ev);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<EventResponseDto>.Ok(MapDto(ev));
        }

        public async Task<ServiceResult<EventResponseDto>> CancelAsync(
            int id,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(id, cancellationToken);
            if (ev is null)
            {
                return ServiceResult<EventResponseDto>.Fail("Event not found.", ServiceErrorType.NotFound);
            }

            if (!isAdmin && ev.OrganiserId != requesterId)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    "You can only cancel events you created.",
                    ServiceErrorType.Forbidden);
            }

            if (ev.Status is EventStatus.Cancelled or EventStatus.Completed)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    $"Event is already {ev.Status}.",
                    ServiceErrorType.Validation);
            }

            ev.Status = EventStatus.Cancelled;
            ev.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.Events.Update(ev);

            var activeBookings = ev.Bookings
                .Where(b => b.Status is BookingStatus.Confirmed or BookingStatus.Waitlisted)
                .ToList();

            foreach (var booking in activeBookings)
            {
                booking.Status = BookingStatus.Cancelled;
                booking.CancelledAt = DateTime.UtcNow;
                booking.WaitlistPosition = null;
                _unitOfWork.Bookings.Update(booking);

                await _notificationService.QueueAsync(
                    booking.ParticipantId,
                    ev.Id,
                    NotificationType.CancellationAlert,
                    $"Event Cancelled: {ev.Title}",
                    $"We regret to inform you that '{ev.Title}' scheduled for {ev.StartDateTime:yyyy-MM-dd HH:mm} UTC has been cancelled.",
                    cancellationToken);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult<EventResponseDto>.Ok(MapDto(ev));
        }

        public async Task<ServiceResult<EventResponseDto>> CompleteAsync(
            int id,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(id, cancellationToken);
            if (ev is null)
            {
                return ServiceResult<EventResponseDto>.Fail("Event not found.", ServiceErrorType.NotFound);
            }

            if (!isAdmin && ev.OrganiserId != requesterId)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    "You can only complete events you created.",
                    ServiceErrorType.Forbidden);
            }

            if (ev.Status != EventStatus.Published)
            {
                return ServiceResult<EventResponseDto>.Fail(
                    $"Only Published events can be marked Completed. Current status is {ev.Status}.",
                    ServiceErrorType.Validation);
            }

            ev.Status = EventStatus.Completed;
            ev.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.Events.Update(ev);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<EventResponseDto>.Ok(MapDto(ev));
        }

        internal static EventResponseDto MapDto(Event ev)
        {
            var confirmedCount = ev.Bookings.Count(b =>
                b.Status is BookingStatus.Confirmed or BookingStatus.Attended);
            var waitlistCount = ev.Bookings.Count(b => b.Status == BookingStatus.Waitlisted);

            return new EventResponseDto
            {
                Id = ev.Id,
                Title = ev.Title,
                Description = ev.Description,
                Category = ev.Category,
                Venue = ev.Venue,
                IsOnline = ev.IsOnline,
                MeetingLink = ev.MeetingLink,
                StartDateTime = ev.StartDateTime,
                EndDateTime = ev.EndDateTime,
                Capacity = ev.Capacity,
                ConfirmedCount = confirmedCount,
                AvailableSeats = Math.Max(0, ev.Capacity - confirmedCount),
                WaitlistCount = waitlistCount,
                Status = ev.Status,
                OrganiserId = ev.OrganiserId,
                OrganiserName = ev.Organiser?.FullName ?? string.Empty,
                CreatedAt = ev.CreatedAt,
                UpdatedAt = ev.UpdatedAt
            };
        }
    }
}
