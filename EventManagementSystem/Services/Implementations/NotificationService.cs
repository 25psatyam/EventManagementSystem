using EventManagementSystem.Common;
using EventManagementSystem.DTOs;
using EventManagementSystem.Models;
using EventManagementSystem.Repositories.Interfaces;
using EventManagementSystem.Services.Interfaces;

namespace EventManagementSystem.Services.Implementations
{
    public class NotificationService : INotificationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(IUnitOfWork unitOfWork, ILogger<NotificationService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task QueueAsync(
            string userId,
            int? eventId,
            NotificationType type,
            string title,
            string message,
            CancellationToken cancellationToken = default)
        {
            var notification = new Notification
            {
                UserId = userId,
                EventId = eventId,
                Type = type,
                Title = title,
                Message = message,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Notifications.AddAsync(notification, cancellationToken);
            _logger.LogInformation("Queued notification ({Type}) for user {UserId} on event {EventId}", type, userId, eventId);
        }

        public async Task<ServiceResult<IReadOnlyList<NotificationResponseDto>>> GetMyNotificationsAsync(
            string userId,
            bool unreadOnly = false,
            CancellationToken cancellationToken = default)
        {
            var items = await _unitOfWork.Notifications.GetByUserAsync(userId, unreadOnly, cancellationToken);
            var dtos = items.Select(MapDto).ToList();
            return ServiceResult<IReadOnlyList<NotificationResponseDto>>.Ok(dtos);
        }

        public async Task<ServiceResult<NotificationResponseDto>> MarkAsReadAsync(
            int notificationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var notification = await _unitOfWork.Notifications.GetByIdAsync(notificationId, cancellationToken);
            if (notification is null)
            {
                return ServiceResult<NotificationResponseDto>.Fail("Notification not found.", ServiceErrorType.NotFound);
            }

            if (notification.UserId != userId)
            {
                return ServiceResult<NotificationResponseDto>.Fail(
                    "You cannot modify another user's notification.",
                    ServiceErrorType.Forbidden);
            }

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                _unitOfWork.Notifications.Update(notification);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return ServiceResult<NotificationResponseDto>.Ok(MapDto(notification));
        }

        public async Task<ServiceResult<ReminderBroadcastResultDto>> SendEventRemindersAsync(
            int eventId,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(eventId, cancellationToken);
            if (ev is null)
            {
                return ServiceResult<ReminderBroadcastResultDto>.Fail("Event not found.", ServiceErrorType.NotFound);
            }

            if (!isAdmin && ev.OrganiserId != requesterId)
            {
                return ServiceResult<ReminderBroadcastResultDto>.Fail(
                    "Only the event organiser or an admin can send event reminders.",
                    ServiceErrorType.Forbidden);
            }

            if (ev.Status != EventStatus.Published)
            {
                return ServiceResult<ReminderBroadcastResultDto>.Fail(
                    "Reminders can only be sent for published events.",
                    ServiceErrorType.Validation);
            }

            var confirmedBookings = ev.Bookings
                .Where(b => b.Status == BookingStatus.Confirmed)
                .ToList();

            foreach (var booking in confirmedBookings)
            {
                await QueueAsync(
                    booking.ParticipantId,
                    ev.Id,
                    NotificationType.EventReminder,
                    $"Reminder: {ev.Title}",
                    $"Your event '{ev.Title}' starts on {ev.StartDateTime:yyyy-MM-dd HH:mm} UTC at {ev.Venue}.",
                    cancellationToken);
            }

            if (confirmedBookings.Count > 0)
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return ServiceResult<ReminderBroadcastResultDto>.Ok(new ReminderBroadcastResultDto
            {
                EventId = ev.Id,
                NotificationsSent = confirmedBookings.Count
            });
        }

        private static NotificationResponseDto MapDto(Notification n) => new()
        {
            Id = n.Id,
            EventId = n.EventId,
            Type = n.Type,
            Title = n.Title,
            Message = n.Message,
            IsRead = n.IsRead,
            CreatedAt = n.CreatedAt
        };
    }
}
