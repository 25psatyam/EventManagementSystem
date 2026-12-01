using System.ComponentModel.DataAnnotations;

namespace EventManagementSystem.Models
{
    /// <summary>
    /// Represents a corporate or community event managed on the platform.
    /// </summary>
    public class Event
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(4000)]
        public string Description { get; set; } = string.Empty;

        public EventCategory Category { get; set; } = EventCategory.Other;

        [Required]
        [MaxLength(250)]
        public string Venue { get; set; } = string.Empty;

        public bool IsOnline { get; set; }

        [MaxLength(500)]
        public string? MeetingLink { get; set; }

        public DateTime StartDateTime { get; set; }

        public DateTime EndDateTime { get; set; }

        [Range(1, 100000)]
        public int Capacity { get; set; }

        public EventStatus Status { get; set; } = EventStatus.Draft;

        [Required]
        public string OrganiserId { get; set; } = string.Empty;

        public ApplicationUser? Organiser { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    }
}
