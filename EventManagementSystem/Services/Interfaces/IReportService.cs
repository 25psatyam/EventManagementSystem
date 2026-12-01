using EventManagementSystem.Common;
using EventManagementSystem.DTOs;

namespace EventManagementSystem.Services.Interfaces
{
    public interface IReportService
    {
        Task<ServiceResult<DashboardReportDto>> GetDashboardAsync(
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<EventAttendanceReportDto>> GetEventAttendanceAsync(
            int eventId,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<IReadOnlyList<EventAttendanceReportDto>>> GetAllAttendanceAsync(
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default);
    }
}
