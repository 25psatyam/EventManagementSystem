using EventManagementSystem.Common;
using EventManagementSystem.DTOs;
using EventManagementSystem.Models;
using EventManagementSystem.Repositories.Interfaces;
using EventManagementSystem.Services.Interfaces;

namespace EventManagementSystem.Services.Implementations
{
    public class ReportService : IReportService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ReportService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<DashboardReportDto>> GetDashboardAsync(
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var events = await _unitOfWork.Events.GetEventsWithBookingsAsync(
                isAdmin ? null : requesterId,
                cancellationToken);

            var allBookings = events.SelectMany(e => e.Bookings).ToList();
            var now = DateTime.UtcNow;

            var activeEvents = events
                .Where(e => e.Status is EventStatus.Published or EventStatus.Completed)
                .ToList();

            var totalCapacity = activeEvents.Sum(e => e.Capacity);
            var activeSeatsFilled = activeEvents.Sum(e =>
                e.Bookings.Count(b => b.Status is BookingStatus.Confirmed or BookingStatus.Attended));

            var utilization = totalCapacity > 0
                ? Math.Round(activeSeatsFilled * 100.0 / totalCapacity, 2)
                : 0;

            var categoryBreakdown = events
                .GroupBy(e => e.Category)
                .Select(g => new CategoryCountDto
                {
                    Category = g.Key,
                    EventCount = g.Count(),
                    ConfirmedBookings = g.Sum(ev =>
                        ev.Bookings.Count(b => b.Status is BookingStatus.Confirmed or BookingStatus.Attended))
                })
                .OrderByDescending(c => c.EventCount)
                .ToList();

            return ServiceResult<DashboardReportDto>.Ok(new DashboardReportDto
            {
                TotalEvents = events.Count,
                PublishedEvents = events.Count(e => e.Status == EventStatus.Published),
                DraftEvents = events.Count(e => e.Status == EventStatus.Draft),
                CancelledEvents = events.Count(e => e.Status == EventStatus.Cancelled),
                CompletedEvents = events.Count(e => e.Status == EventStatus.Completed),
                UpcomingEventsCount = events.Count(e => e.Status == EventStatus.Published && e.StartDateTime >= now),
                TotalBookings = allBookings.Count,
                ConfirmedBookings = allBookings.Count(b => b.Status == BookingStatus.Confirmed),
                WaitlistedBookings = allBookings.Count(b => b.Status == BookingStatus.Waitlisted),
                CancelledBookings = allBookings.Count(b => b.Status == BookingStatus.Cancelled),
                AttendedBookings = allBookings.Count(b => b.Status == BookingStatus.Attended),
                TotalActiveCapacity = totalCapacity,
                CapacityUtilizationPercent = utilization,
                CategoryBreakdown = categoryBreakdown
            });
        }

        public async Task<ServiceResult<EventAttendanceReportDto>> GetEventAttendanceAsync(
            int eventId,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(eventId, cancellationToken);
            if (ev is null)
            {
                return ServiceResult<EventAttendanceReportDto>.Fail("Event not found.", ServiceErrorType.NotFound);
            }

            if (!isAdmin && ev.OrganiserId != requesterId)
            {
                return ServiceResult<EventAttendanceReportDto>.Fail(
                    "You can only view attendance reports for your own events.",
                    ServiceErrorType.Forbidden);
            }

            return ServiceResult<EventAttendanceReportDto>.Ok(MapAttendance(ev));
        }

        public async Task<ServiceResult<IReadOnlyList<EventAttendanceReportDto>>> GetAllAttendanceAsync(
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var events = await _unitOfWork.Events.GetEventsWithBookingsAsync(
                isAdmin ? null : requesterId,
                cancellationToken);

            return ServiceResult<IReadOnlyList<EventAttendanceReportDto>>.Ok(
                events.Select(MapAttendance).ToList());
        }

        private static EventAttendanceReportDto MapAttendance(Event ev)
        {
            var confirmedOrAttended = ev.Bookings.Count(b =>
                b.Status is BookingStatus.Confirmed or BookingStatus.Attended);
            var attended = ev.Bookings.Count(b => b.Status == BookingStatus.Attended);
            var waitlisted = ev.Bookings.Count(b => b.Status == BookingStatus.Waitlisted);
            var cancelled = ev.Bookings.Count(b => b.Status == BookingStatus.Cancelled);

            var attendanceRate = confirmedOrAttended > 0
                ? Math.Round(attended * 100.0 / confirmedOrAttended, 2)
                : 0;

            var participants = ev.Bookings
                .OrderBy(b => b.Status)
                .ThenBy(b => b.BookedAt)
                .Select(b => new ParticipantAttendanceDto
                {
                    BookingId = b.Id,
                    ParticipantId = b.ParticipantId,
                    FullName = b.Participant?.FullName ?? string.Empty,
                    Email = b.Participant?.Email ?? string.Empty,
                    Department = b.Participant?.Department,
                    Status = b.Status,
                    BookedAt = b.BookedAt,
                    CheckedInAt = b.CheckedInAt
                })
                .ToList();

            return new EventAttendanceReportDto
            {
                EventId = ev.Id,
                EventTitle = ev.Title,
                Category = ev.Category,
                StartDateTime = ev.StartDateTime,
                Status = ev.Status,
                Capacity = ev.Capacity,
                ConfirmedCount = confirmedOrAttended,
                AttendedCount = attended,
                WaitlistedCount = waitlisted,
                CancelledCount = cancelled,
                AttendanceRatePercent = attendanceRate,
                Participants = participants
            };
        }
    }
}
