using System.ComponentModel.DataAnnotations;
using EventManagementSystem.Models;

namespace EventManagementSystem.DTOs
{
    public class CreateBookingDto
    {
        [Range(1, int.MaxValue)]
        public int EventId { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }
    }

    public class BookingResponseDto
    {
        public int Id { get; set; }
        public int EventId { get; set; }
        public string EventTitle { get; set; } = string.Empty;
        public DateTime EventStartDateTime { get; set; }
        public string EventVenue { get; set; } = string.Empty;
        public EventStatus EventStatus { get; set; }
        public string ParticipantId { get; set; } = string.Empty;
        public string ParticipantName { get; set; } = string.Empty;
        public string ParticipantEmail { get; set; } = string.Empty;
        public BookingStatus Status { get; set; }
        public int? WaitlistPosition { get; set; }
        public DateTime BookedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        public DateTime? CheckedInAt { get; set; }
        public string? Notes { get; set; }
    }
}
