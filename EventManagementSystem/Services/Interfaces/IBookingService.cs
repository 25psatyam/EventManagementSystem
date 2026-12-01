using EventManagementSystem.Common;
using EventManagementSystem.DTOs;

namespace EventManagementSystem.Services.Interfaces
{
    public interface IBookingService
    {
        Task<ServiceResult<BookingResponseDto>> CreateBookingAsync(
            CreateBookingDto dto,
            string participantId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<BookingResponseDto>> CancelBookingAsync(
            int bookingId,
            string requesterId,
            bool isAdmin,
            bool isOrganiser,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<IReadOnlyList<BookingResponseDto>>> GetMyBookingsAsync(
            string participantId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<IReadOnlyList<BookingResponseDto>>> GetEventBookingsAsync(
            int eventId,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<BookingResponseDto>> MarkAttendedAsync(
            int bookingId,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default);
    }
}
