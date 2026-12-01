using System.ComponentModel.DataAnnotations;

namespace EventManagementSystem.Models
{
    /// <summary>
    /// Represents a participant registration or waitlisted seat for an event.
    /// </summary>
    public class Booking
    {
        public int Id { get; set; }

        public int EventId { get; set; }

        public Event? Event { get; set; }

        [Required]
        public string ParticipantId { get; set; } = string.Empty;

        public ApplicationUser? Participant { get; set; }

        public BookingStatus Status { get; set; } = BookingStatus.Confirmed;

        public int? WaitlistPosition { get; set; }

        public DateTime BookedAt { get; set; } = DateTime.UtcNow;

        public DateTime? CancelledAt { get; set; }

        public DateTime? CheckedInAt { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }
    }
}
