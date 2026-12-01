using EventManagementSystem.Models;

namespace EventManagementSystem.Services.Interfaces
{
    public interface IJwtTokenService
    {
        (string Token, DateTime ExpiresAt) GenerateToken(ApplicationUser user, IList<string> roles);
    }
}
