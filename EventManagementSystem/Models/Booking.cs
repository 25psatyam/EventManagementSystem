namespace EventManagementSystem.Models
{
    public class Booking
    {
        public int Id { get; set; }
        public int EventId { get; set; }
        public Event? Event { get; set; }
        public string UserId { get; set; } = string.Empty;
        public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
        public DateTime BookedAt { get; set; } = DateTime.UtcNow;
        public DateTime? CancelledAt { get; set; }
    }
}
