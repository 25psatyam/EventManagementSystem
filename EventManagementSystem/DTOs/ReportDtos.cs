using EventManagementSystem.Models;

namespace EventManagementSystem.DTOs
{
    public class DashboardReportDto
    {
        public int TotalEvents { get; set; }
        public int PublishedEvents { get; set; }
        public int DraftEvents { get; set; }
        public int CancelledEvents { get; set; }
        public int CompletedEvents { get; set; }
        public int UpcomingEventsCount { get; set; }
        public int TotalBookings { get; set; }
        public int ConfirmedBookings { get; set; }
        public int WaitlistedBookings { get; set; }
        public int CancelledBookings { get; set; }
        public int AttendedBookings { get; set; }
        public int TotalActiveCapacity { get; set; }
        public double CapacityUtilizationPercent { get; set; }
        public IReadOnlyList<CategoryCountDto> CategoryBreakdown { get; set; } = [];
    }

    public class CategoryCountDto
    {
        public EventCategory Category { get; set; }
        public int EventCount { get; set; }
        public int ConfirmedBookings { get; set; }
    }

    public class EventAttendanceReportDto
    {
        public int EventId { get; set; }
        public string EventTitle { get; set; } = string.Empty;
        public EventCategory Category { get; set; }
        public DateTime StartDateTime { get; set; }
        public EventStatus Status { get; set; }
        public int Capacity { get; set; }
        public int ConfirmedCount { get; set; }
        public int AttendedCount { get; set; }
        public int WaitlistedCount { get; set; }
        public int CancelledCount { get; set; }
        public double AttendanceRatePercent { get; set; }
        public IReadOnlyList<ParticipantAttendanceDto> Participants { get; set; } = [];
    }

    public class ParticipantAttendanceDto
    {
        public int BookingId { get; set; }
        public string ParticipantId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Department { get; set; }
        public BookingStatus Status { get; set; }
        public DateTime BookedAt { get; set; }
        public DateTime? CheckedInAt { get; set; }
    }
}
