using System.ComponentModel.DataAnnotations;
using EventManagementSystem.Models;

namespace EventManagementSystem.DTOs
{
    public class CreateEventDto
    {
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

        public bool PublishImmediately { get; set; }
    }

    public class UpdateEventDto
    {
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
    }

    public class EventResponseDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public EventCategory Category { get; set; }
        public string Venue { get; set; } = string.Empty;
        public bool IsOnline { get; set; }
        public string? MeetingLink { get; set; }
        public DateTime StartDateTime { get; set; }
        public DateTime EndDateTime { get; set; }
        public int Capacity { get; set; }
        public int ConfirmedCount { get; set; }
        public int AvailableSeats { get; set; }
        public int WaitlistCount { get; set; }
        public EventStatus Status { get; set; }
        public string OrganiserId { get; set; } = string.Empty;
        public string OrganiserName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
