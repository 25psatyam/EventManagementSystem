using EventManagementSystem.Models;

namespace EventManagementSystem.DTOs
{
    public class NotificationResponseDto
    {
        public int Id { get; set; }
        public int? EventId { get; set; }
        public NotificationType Type { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class ReminderBroadcastResultDto
    {
        public int EventId { get; set; }
        public int NotificationsSent { get; set; }
    }
}
