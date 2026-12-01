using EventManagementSystem.Common;
using EventManagementSystem.DTOs;

namespace EventManagementSystem.Services.Interfaces
{
    public interface IAuthService
    {
        Task<ServiceResult<AuthResponseDto>> RegisterAsync(RegisterRequestDto dto, CancellationToken cancellationToken = default);
        Task<ServiceResult<AuthResponseDto>> LoginAsync(LoginRequestDto dto, CancellationToken cancellationToken = default);
        Task<ServiceResult<UserProfileDto>> GetProfileAsync(string userId, CancellationToken cancellationToken = default);
        Task<ServiceResult<UserProfileDto>> UpdateProfileAsync(string userId, UpdateProfileDto dto, CancellationToken cancellationToken = default);
        Task<ServiceResult<bool>> ChangePasswordAsync(string userId, ChangePasswordDto dto, CancellationToken cancellationToken = default);
        Task<ServiceResult<ForgotPasswordResponseDto>> ForgotPasswordAsync(ForgotPasswordRequestDto dto, bool includeTokenInResponse, CancellationToken cancellationToken = default);
        Task<ServiceResult<bool>> ResetPasswordAsync(ResetPasswordRequestDto dto, CancellationToken cancellationToken = default);
        Task<ServiceResult<IReadOnlyList<UserProfileDto>>> GetAllUsersAsync(CancellationToken cancellationToken = default);
        Task<ServiceResult<UserProfileDto>> GetUserByIdAsync(string userId, CancellationToken cancellationToken = default);
        Task<ServiceResult<UserProfileDto>> UpdateUserRoleAsync(string userId, string role, CancellationToken cancellationToken = default);
        Task<ServiceResult<UserProfileDto>> UpdateUserStatusAsync(string userId, bool isActive, CancellationToken cancellationToken = default);
    }
}
