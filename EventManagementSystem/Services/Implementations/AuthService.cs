using EventManagementSystem.Common;
using EventManagementSystem.DTOs;
using EventManagementSystem.Models;
using EventManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            IJwtTokenService jwtTokenService,
            ILogger<AuthService> logger)
        {
            _userManager = userManager;
            _jwtTokenService = jwtTokenService;
            _logger = logger;
        }

        public async Task<ServiceResult<AuthResponseDto>> RegisterAsync(
            RegisterRequestDto dto,
            CancellationToken cancellationToken = default)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var existingUser = await _userManager.FindByEmailAsync(normalizedEmail);
            if (existingUser is not null)
            {
                return ServiceResult<AuthResponseDto>.Fail(
                    "An account with this email already exists.",
                    ServiceErrorType.Conflict);
            }

            var user = new ApplicationUser
            {
                UserName = normalizedEmail,
                Email = normalizedEmail,
                FullName = dto.FullName.Trim(),
                Department = dto.Department?.Trim(),
                EmailConfirmed = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, dto.Password);
            if (!createResult.Succeeded)
            {
                return ServiceResult<AuthResponseDto>.Fail(
                    string.Join(" ", createResult.Errors.Select(e => e.Description)),
                    ServiceErrorType.Validation);
            }

            var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Participant);
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                return ServiceResult<AuthResponseDto>.Fail(
                    "Failed to assign default Participant role.",
                    ServiceErrorType.Validation);
            }

            var roles = await _userManager.GetRolesAsync(user);
            var (token, expiresAt) = _jwtTokenService.GenerateToken(user, roles);

            return ServiceResult<AuthResponseDto>.Ok(new AuthResponseDto
            {
                Token = token,
                ExpiresAt = expiresAt,
                User = MapProfile(user, roles)
            });
        }

        public async Task<ServiceResult<AuthResponseDto>> LoginAsync(
            LoginRequestDto dto,
            CancellationToken cancellationToken = default)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await _userManager.FindByEmailAsync(normalizedEmail);
            if (user is null)
            {
                return ServiceResult<AuthResponseDto>.Fail(
                    "Invalid email or password.",
                    ServiceErrorType.Unauthorized);
            }

            if (!user.IsActive)
            {
                return ServiceResult<AuthResponseDto>.Fail(
                    "This user account is deactivated. Please contact an administrator.",
                    ServiceErrorType.Forbidden);
            }

            var validPassword = await _userManager.CheckPasswordAsync(user, dto.Password);
            if (!validPassword)
            {
                return ServiceResult<AuthResponseDto>.Fail(
                    "Invalid email or password.",
                    ServiceErrorType.Unauthorized);
            }

            var roles = await _userManager.GetRolesAsync(user);
            var (token, expiresAt) = _jwtTokenService.GenerateToken(user, roles);

            return ServiceResult<AuthResponseDto>.Ok(new AuthResponseDto
            {
                Token = token,
                ExpiresAt = expiresAt,
                User = MapProfile(user, roles)
            });
        }

        public async Task<ServiceResult<UserProfileDto>> GetProfileAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return ServiceResult<UserProfileDto>.Fail("User not found.", ServiceErrorType.NotFound);
            }

            var roles = await _userManager.GetRolesAsync(user);
            return ServiceResult<UserProfileDto>.Ok(MapProfile(user, roles));
        }

        public async Task<ServiceResult<UserProfileDto>> UpdateProfileAsync(
            string userId,
            UpdateProfileDto dto,
            CancellationToken cancellationToken = default)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return ServiceResult<UserProfileDto>.Fail("User not found.", ServiceErrorType.NotFound);
            }

            user.FullName = dto.FullName.Trim();
            user.Department = dto.Department?.Trim();
            user.PhoneNumber = dto.PhoneNumber?.Trim();
            user.UpdatedAt = DateTime.UtcNow;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                return ServiceResult<UserProfileDto>.Fail(
                    string.Join(" ", result.Errors.Select(e => e.Description)),
                    ServiceErrorType.Validation);
            }

            var roles = await _userManager.GetRolesAsync(user);
            return ServiceResult<UserProfileDto>.Ok(MapProfile(user, roles));
        }

        public async Task<ServiceResult<bool>> ChangePasswordAsync(
            string userId,
            ChangePasswordDto dto,
            CancellationToken cancellationToken = default)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return ServiceResult<bool>.Fail("User not found.", ServiceErrorType.NotFound);
            }

            var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
            if (!result.Succeeded)
            {
                return ServiceResult<bool>.Fail(
                    string.Join(" ", result.Errors.Select(e => e.Description)),
                    ServiceErrorType.Validation);
            }

            user.UpdatedAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);
            return ServiceResult<bool>.Ok(true);
        }

        public async Task<ServiceResult<ForgotPasswordResponseDto>> ForgotPasswordAsync(
            ForgotPasswordRequestDto dto,
            bool includeTokenInResponse,
            CancellationToken cancellationToken = default)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await _userManager.FindByEmailAsync(normalizedEmail);
            if (user is null)
            {
                // Avoid leaking whether an email is registered
                return ServiceResult<ForgotPasswordResponseDto>.Ok(new ForgotPasswordResponseDto
                {
                    Message = "If an account exists for that email, a password reset token has been generated."
                });
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            _logger.LogInformation("Generated password reset token for user {UserId}", user.Id);

            return ServiceResult<ForgotPasswordResponseDto>.Ok(new ForgotPasswordResponseDto
            {
                Message = "If an account exists for that email, a password reset token has been generated.",
                ResetToken = includeTokenInResponse ? token : null
            });
        }

        public async Task<ServiceResult<bool>> ResetPasswordAsync(
            ResetPasswordRequestDto dto,
            CancellationToken cancellationToken = default)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await _userManager.FindByEmailAsync(normalizedEmail);
            if (user is null)
            {
                return ServiceResult<bool>.Fail("Invalid password reset request.", ServiceErrorType.Validation);
            }

            var result = await _userManager.ResetPasswordAsync(user, dto.Token, dto.NewPassword);
            if (!result.Succeeded)
            {
                return ServiceResult<bool>.Fail(
                    string.Join(" ", result.Errors.Select(e => e.Description)),
                    ServiceErrorType.Validation);
            }

            user.UpdatedAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);
            return ServiceResult<bool>.Ok(true);
        }

        public async Task<ServiceResult<IReadOnlyList<UserProfileDto>>> GetAllUsersAsync(
            CancellationToken cancellationToken = default)
        {
            var users = await _userManager.Users
                .AsNoTracking()
                .OrderBy(u => u.FullName)
                .ToListAsync(cancellationToken);

            var profiles = new List<UserProfileDto>(users.Count);
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                profiles.Add(MapProfile(user, roles));
            }

            return ServiceResult<IReadOnlyList<UserProfileDto>>.Ok(profiles);
        }

        public async Task<ServiceResult<UserProfileDto>> GetUserByIdAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return ServiceResult<UserProfileDto>.Fail("User not found.", ServiceErrorType.NotFound);
            }

            var roles = await _userManager.GetRolesAsync(user);
            return ServiceResult<UserProfileDto>.Ok(MapProfile(user, roles));
        }

        public async Task<ServiceResult<UserProfileDto>> UpdateUserRoleAsync(
            string userId,
            string role,
            CancellationToken cancellationToken = default)
        {
            var matchedRole = AppRoles.All.FirstOrDefault(r => string.Equals(r, role.Trim(), StringComparison.OrdinalIgnoreCase));
            if (matchedRole is null)
            {
                return ServiceResult<UserProfileDto>.Fail(
                    $"Invalid role '{role}'. Allowed roles: {string.Join(", ", AppRoles.All)}.",
                    ServiceErrorType.Validation);
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return ServiceResult<UserProfileDto>.Fail("User not found.", ServiceErrorType.NotFound);
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Count > 0)
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                if (!removeResult.Succeeded)
                {
                    return ServiceResult<UserProfileDto>.Fail(
                        string.Join(" ", removeResult.Errors.Select(e => e.Description)),
                        ServiceErrorType.Validation);
                }
            }

            var addResult = await _userManager.AddToRoleAsync(user, matchedRole);
            if (!addResult.Succeeded)
            {
                return ServiceResult<UserProfileDto>.Fail(
                    string.Join(" ", addResult.Errors.Select(e => e.Description)),
                    ServiceErrorType.Validation);
            }

            user.UpdatedAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);

            var updatedRoles = await _userManager.GetRolesAsync(user);
            return ServiceResult<UserProfileDto>.Ok(MapProfile(user, updatedRoles));
        }

        public async Task<ServiceResult<UserProfileDto>> UpdateUserStatusAsync(
            string userId,
            bool isActive,
            CancellationToken cancellationToken = default)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return ServiceResult<UserProfileDto>.Fail("User not found.", ServiceErrorType.NotFound);
            }

            user.IsActive = isActive;
            user.UpdatedAt = DateTime.UtcNow;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                return ServiceResult<UserProfileDto>.Fail(
                    string.Join(" ", result.Errors.Select(e => e.Description)),
                    ServiceErrorType.Validation);
            }

            var roles = await _userManager.GetRolesAsync(user);
            return ServiceResult<UserProfileDto>.Ok(MapProfile(user, roles));
        }

        private static UserProfileDto MapProfile(ApplicationUser user, IList<string> roles) => new()
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Department = user.Department,
            PhoneNumber = user.PhoneNumber,
            IsActive = user.IsActive,
            Roles = roles.ToList(),
            CreatedAt = user.CreatedAt
        };
    }
}
