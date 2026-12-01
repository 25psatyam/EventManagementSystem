using EventManagementSystem.Common;
using EventManagementSystem.DTOs;
using EventManagementSystem.Models;

namespace EventManagementSystem.Services.Interfaces
{
    public interface INotificationService
    {
        Task QueueAsync(
            string userId,
            int? eventId,
            NotificationType type,
            string title,
            string message,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<IReadOnlyList<NotificationResponseDto>>> GetMyNotificationsAsync(
            string userId,
            bool unreadOnly = false,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<NotificationResponseDto>> MarkAsReadAsync(
            int notificationId,
            string userId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<ReminderBroadcastResultDto>> SendEventRemindersAsync(
            int eventId,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default);
    }
}
