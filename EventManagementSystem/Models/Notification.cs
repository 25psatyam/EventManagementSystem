using System.ComponentModel.DataAnnotations;

namespace EventManagementSystem.Models
{
    /// <summary>
    /// Stores user-facing notifications for confirmations, waitlist updates, reminders, and cancellations.
    /// </summary>
    public class Notification
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public ApplicationUser? User { get; set; }

        public int? EventId { get; set; }

        public Event? Event { get; set; }

        public NotificationType Type { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(1000)]
        public string Message { get; set; } = string.Empty;

        public bool IsRead { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
