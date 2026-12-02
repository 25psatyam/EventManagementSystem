using EventManagementSystem.Common;
using EventManagementSystem.DTOs;
using EventManagementSystem.Models;
using EventManagementSystem.Repositories.Interfaces;
using EventManagementSystem.Services.Interfaces;

namespace EventManagementSystem.Services.Implementations
{
    public class BookingService : IBookingService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationService _notificationService;

        public BookingService(IUnitOfWork unitOfWork, INotificationService notificationService)
        {
            _unitOfWork = unitOfWork;
            _notificationService = notificationService;
        }

        public Task<ServiceResult<BookingResponseDto>> CreateBookingAsync(
            CreateBookingDto dto,
            string participantId,
            CancellationToken cancellationToken = default)
        {
            return _unitOfWork.ExecuteInTransactionAsync(
                () => CreateBookingCoreAsync(dto, participantId, cancellationToken),
                cancellationToken);
        }

        private async Task<ServiceResult<BookingResponseDto>> CreateBookingCoreAsync(
            CreateBookingDto dto,
            string participantId,
            CancellationToken cancellationToken)
        {
            // Row lock on the event: concurrent bookings for this event wait here,
            // so the seat count below is always up to date.
            var ev = await _unitOfWork.Events.GetByIdForUpdateAsync(dto.EventId, cancellationToken);
            if (ev is null)
            {
                return ServiceResult<BookingResponseDto>.Fail("Event not found.", ServiceErrorType.NotFound);
            }

            if (ev.Status != EventStatus.Published)
            {
                return ServiceResult<BookingResponseDto>.Fail(
                    $"Bookings are only allowed for published events. Current event status is {ev.Status}.",
                    ServiceErrorType.Validation);
            }

            if (ev.EndDateTime <= DateTime.UtcNow)
            {
                return ServiceResult<BookingResponseDto>.Fail(
                    "Cannot book an event that has already ended.",
                    ServiceErrorType.Validation);
            }

            var existingActive = await _unitOfWork.Bookings.GetActiveBookingForUserAsync(
                dto.EventId,
                participantId,
                cancellationToken);

            if (existingActive is not null)
            {
                return ServiceResult<BookingResponseDto>.Fail(
                    "You already have an active or waitlisted booking for this event.",
                    ServiceErrorType.Conflict);
            }

            var confirmedSeats = await _unitOfWork.Bookings.CountConfirmedSeatsAsync(dto.EventId, cancellationToken);
            var isConfirmed = confirmedSeats < ev.Capacity;

            int? waitlistPosition = null;
            if (!isConfirmed)
            {
                var currentWaitlist = await _unitOfWork.Bookings.GetWaitlistedOrderedAsync(dto.EventId, cancellationToken);
                waitlistPosition = currentWaitlist.Count + 1;
            }

            var booking = new Booking
            {
                EventId = dto.EventId,
                ParticipantId = participantId,
                Status = isConfirmed ? BookingStatus.Confirmed : BookingStatus.Waitlisted,
                WaitlistPosition = waitlistPosition,
                BookedAt = DateTime.UtcNow,
                Notes = dto.Notes?.Trim()
            };

            await _unitOfWork.Bookings.AddAsync(booking, cancellationToken);

            if (isConfirmed)
            {
                await _notificationService.QueueAsync(
                    participantId,
                    ev.Id,
                    NotificationType.BookingConfirmation,
                    $"Booking Confirmed: {ev.Title}",
                    $"Your seat for '{ev.Title}' on {ev.StartDateTime:yyyy-MM-dd HH:mm} UTC at {ev.Venue} is confirmed.",
                    cancellationToken);
            }
            else
            {
                await _notificationService.QueueAsync(
                    participantId,
                    ev.Id,
                    NotificationType.WaitlistAdded,
                    $"Added to Waitlist: {ev.Title}",
                    $"'{ev.Title}' is currently at full capacity. You have been placed on the waitlist at position #{waitlistPosition}.",
                    cancellationToken);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var saved = await _unitOfWork.Bookings.GetByIdWithDetailsAsync(booking.Id, cancellationToken) ?? booking;
            return ServiceResult<BookingResponseDto>.Ok(MapDto(saved));
        }

        public Task<ServiceResult<BookingResponseDto>> CancelBookingAsync(
            int bookingId,
            string requesterId,
            bool isAdmin,
            bool isOrganiser,
            CancellationToken cancellationToken = default)
        {
            return _unitOfWork.ExecuteInTransactionAsync(
                () => CancelBookingCoreAsync(bookingId, requesterId, isAdmin, isOrganiser, cancellationToken),
                cancellationToken);
        }

        private async Task<ServiceResult<BookingResponseDto>> CancelBookingCoreAsync(
            int bookingId,
            string requesterId,
            bool isAdmin,
            bool isOrganiser,
            CancellationToken cancellationToken)
        {
            var eventId = await _unitOfWork.Bookings.GetEventIdAsync(bookingId, cancellationToken);
            if (eventId is null)
            {
                return ServiceResult<BookingResponseDto>.Fail("Booking not found.", ServiceErrorType.NotFound);
            }

            // Same lock as CreateBooking, taken BEFORE reading the booking, so cancel + promotion
            // cannot interleave with another cancel or a new booking on this event.
            await _unitOfWork.Events.GetByIdForUpdateAsync(eventId.Value, cancellationToken);

            var booking = await _unitOfWork.Bookings.GetByIdWithDetailsAsync(bookingId, cancellationToken);
            if (booking is null)
            {
                return ServiceResult<BookingResponseDto>.Fail("Booking not found.", ServiceErrorType.NotFound);
            }

            var isOwner = booking.ParticipantId == requesterId;
            var isEventOrganiser = isOrganiser && booking.Event?.OrganiserId == requesterId;
            if (!isOwner && !isAdmin && !isEventOrganiser)
            {
                return ServiceResult<BookingResponseDto>.Fail(
                    "You are not authorized to cancel this booking.",
                    ServiceErrorType.Forbidden);
            }

            if (booking.Status == BookingStatus.Cancelled)
            {
                return ServiceResult<BookingResponseDto>.Fail(
                    "Booking is already cancelled.",
                    ServiceErrorType.Validation);
            }

            if (booking.Status == BookingStatus.Attended)
            {
                return ServiceResult<BookingResponseDto>.Fail(
                    "Cannot cancel a booking that has already been marked as attended.",
                    ServiceErrorType.Validation);
            }

            var wasConfirmed = booking.Status == BookingStatus.Confirmed;
            var wasWaitlisted = booking.Status == BookingStatus.Waitlisted;

            booking.Status = BookingStatus.Cancelled;
            booking.CancelledAt = DateTime.UtcNow;
            booking.WaitlistPosition = null;
            _unitOfWork.Bookings.Update(booking);

            var eventTitle = booking.Event?.Title ?? $"Event #{booking.EventId}";
            await _notificationService.QueueAsync(
                booking.ParticipantId,
                booking.EventId,
                NotificationType.CancellationAlert,
                $"Booking Cancelled: {eventTitle}",
                $"Your booking for '{eventTitle}' has been cancelled.",
                cancellationToken);

            if (wasConfirmed && booking.Event is { Status: EventStatus.Published } ev && ev.EndDateTime > DateTime.UtcNow)
            {
                var waitlisted = await _unitOfWork.Bookings.GetWaitlistedOrderedAsync(booking.EventId, cancellationToken);
                if (waitlisted.Count > 0)
                {
                    var promoted = waitlisted[0];
                    promoted.Status = BookingStatus.Confirmed;
                    promoted.WaitlistPosition = null;
                    _unitOfWork.Bookings.Update(promoted);

                    await _notificationService.QueueAsync(
                        promoted.ParticipantId,
                        ev.Id,
                        NotificationType.WaitlistPromoted,
                        $"Waitlist Promoted: {ev.Title}",
                        $"A seat became available for '{ev.Title}'. Your booking has been promoted from the waitlist to Confirmed!",
                        cancellationToken);

                    for (var i = 1; i < waitlisted.Count; i++)
                    {
                        waitlisted[i].WaitlistPosition = i;
                        _unitOfWork.Bookings.Update(waitlisted[i]);
                    }
                }
            }
            else if (wasWaitlisted)
            {
                var remainingWaitlist = (await _unitOfWork.Bookings.GetWaitlistedOrderedAsync(booking.EventId, cancellationToken))
                    .Where(b => b.Id != booking.Id)
                    .ToList();

                for (var i = 0; i < remainingWaitlist.Count; i++)
                {
                    remainingWaitlist[i].WaitlistPosition = i + 1;
                    _unitOfWork.Bookings.Update(remainingWaitlist[i]);
                }
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult<BookingResponseDto>.Ok(MapDto(booking));
        }

        public async Task<ServiceResult<IReadOnlyList<BookingResponseDto>>> GetMyBookingsAsync(
            string participantId,
            CancellationToken cancellationToken = default)
        {
            var bookings = await _unitOfWork.Bookings.GetByParticipantAsync(participantId, cancellationToken);
            return ServiceResult<IReadOnlyList<BookingResponseDto>>.Ok(bookings.Select(MapDto).ToList());
        }

        public async Task<ServiceResult<IReadOnlyList<BookingResponseDto>>> GetEventBookingsAsync(
            int eventId,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var ev = await _unitOfWork.Events.GetByIdAsync(eventId, cancellationToken);
            if (ev is null)
            {
                return ServiceResult<IReadOnlyList<BookingResponseDto>>.Fail("Event not found.", ServiceErrorType.NotFound);
            }

            if (!isAdmin && ev.OrganiserId != requesterId)
            {
                return ServiceResult<IReadOnlyList<BookingResponseDto>>.Fail(
                    "You can only view bookings for your own events.",
                    ServiceErrorType.Forbidden);
            }

            var bookings = await _unitOfWork.Bookings.GetByEventAsync(eventId, cancellationToken);
            return ServiceResult<IReadOnlyList<BookingResponseDto>>.Ok(bookings.Select(MapDto).ToList());
        }

        public async Task<ServiceResult<BookingResponseDto>> MarkAttendedAsync(
            int bookingId,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var booking = await _unitOfWork.Bookings.GetByIdWithDetailsAsync(bookingId, cancellationToken);
            if (booking is null)
            {
                return ServiceResult<BookingResponseDto>.Fail("Booking not found.", ServiceErrorType.NotFound);
            }

            if (!isAdmin && booking.Event?.OrganiserId != requesterId)
            {
                return ServiceResult<BookingResponseDto>.Fail(
                    "You can only check in participants for your own events.",
                    ServiceErrorType.Forbidden);
            }

            if (booking.Status != BookingStatus.Confirmed)
            {
                return ServiceResult<BookingResponseDto>.Fail(
                    $"Only Confirmed bookings can be marked as Attended. Current status is {booking.Status}.",
                    ServiceErrorType.Validation);
            }

            booking.Status = BookingStatus.Attended;
            booking.CheckedInAt = DateTime.UtcNow;
            _unitOfWork.Bookings.Update(booking);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<BookingResponseDto>.Ok(MapDto(booking));
        }

        private static BookingResponseDto MapDto(Booking b) => new()
        {
            Id = b.Id,
            EventId = b.EventId,
            EventTitle = b.Event?.Title ?? string.Empty,
            EventStartDateTime = b.Event?.StartDateTime ?? default,
            EventVenue = b.Event?.Venue ?? string.Empty,
            EventStatus = b.Event?.Status ?? EventStatus.Draft,
            ParticipantId = b.ParticipantId,
            ParticipantName = b.Participant?.FullName ?? string.Empty,
            ParticipantEmail = b.Participant?.Email ?? string.Empty,
            Status = b.Status,
            WaitlistPosition = b.WaitlistPosition,
            BookedAt = b.BookedAt,
            CancelledAt = b.CancelledAt,
            CheckedInAt = b.CheckedInAt,
            Notes = b.Notes
        };
    }
}
