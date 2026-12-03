
using EventManagementSystem.Common;
using EventManagementSystem.DTOs;
using EventManagementSystem.Models;

namespace EventManagementSystem.Services.Interfaces
{
    public interface IEventService
    {
        Task<ServiceResult<IReadOnlyList<EventResponseDto>>> GetEventsAsync(
            string? search,
            EventCategory? category,
            EventStatus? status,
            bool upcomingOnly,
            string? requesterId,
            bool isAdminOrOrganiser,
            bool myEventsOnly,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<EventResponseDto>> GetByIdAsync(
            int id,
            string? requesterId,
            bool isAdminOrOrganiser,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<EventResponseDto>> CreateAsync(
            CreateEventDto dto,
            string organiserId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<EventResponseDto>> UpdateAsync(
            int id,
            UpdateEventDto dto,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<bool>> DeleteAsync(
            int id,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<EventResponseDto>> PublishAsync(
            int id,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<EventResponseDto>> UnpublishAsync(
            int id,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<EventResponseDto>> CancelAsync(
            int id,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<EventResponseDto>> CompleteAsync(
            int id,
            string requesterId,
            bool isAdmin,
            CancellationToken cancellationToken = default);
    }
}
