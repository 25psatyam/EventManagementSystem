using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EventManagementSystem.Models;
using EventManagementSystem.Services.Implementations;
using EventManagementSystem.Tests.Helpers;

namespace EventManagementSystem.Tests
{
    public class JwtTokenServiceTests
    {
        [Fact]
        public void GenerateToken_EmbedsUserIdentityEmailAndRoles()
        {
            var config = TestHelper.CreateJwtConfiguration();
            var jwtService = new JwtTokenService(config);
            var user = new ApplicationUser
            {
                Id = "user-123",
                Email = "organiser@xyzevents.com",
                FullName = "Organiser User"
            };

            var (tokenString, expiresAt) = jwtService.GenerateToken(user, [AppRoles.Organiser]);

            Assert.False(string.IsNullOrWhiteSpace(tokenString));
            Assert.True(expiresAt > DateTime.UtcNow);

            var handler = new JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(tokenString);

            Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.NameIdentifier && c.Value == "user-123");
            Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Email && c.Value == "organiser@xyzevents.com");
            Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == AppRoles.Organiser);
        }

        [Fact]
        public void GenerateToken_WhenKeyMissing_ThrowsInvalidOperationException()
        {
            var config = TestHelper.CreateJwtConfiguration(key: "");
            var jwtService = new JwtTokenService(config);
            var user = new ApplicationUser { Id = "u1", Email = "u1@xyz.com", FullName = "U1" };

            Assert.Throws<InvalidOperationException>(() => jwtService.GenerateToken(user, [AppRoles.Participant]));
        }
    }
}
