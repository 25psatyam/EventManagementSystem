using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EventManagementSystem.Models
{
    /// <summary>
    /// Application user entity extending ASP.NET Identity with profile metadata and navigation links.
    /// </summary>
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [MaxLength(120)]
        public string FullName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? Department { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public ICollection<Event> OrganizedEvents { get; set; } = new List<Event>();

        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    }
}
