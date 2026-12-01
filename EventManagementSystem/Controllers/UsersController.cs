using EventManagementSystem.DTOs;
using EventManagementSystem.Models;
using EventManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagementSystem.Controllers
{
    [Route("api/[controller]")]
    [Authorize(Roles = AppRoles.Admin)]
    public class UsersController : ApiControllerBase
    {
        private readonly IAuthService _authService;

        public UsersController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var result = await _authService.GetAllUsersAsync(cancellationToken);
            return FromServiceResult(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
        {
            var result = await _authService.GetUserByIdAsync(id, cancellationToken);
            return FromServiceResult(result);
        }

        [HttpPatch("{id}/role")]
        public async Task<IActionResult> UpdateRole(
            string id,
            [FromBody] UpdateUserRoleDto dto,
            CancellationToken cancellationToken)
        {
            var result = await _authService.UpdateUserRoleAsync(id, dto.Role, cancellationToken);
            return FromServiceResult(result);
        }

        [HttpPatch("{id}/status")]
        public async Task<IActionResult> UpdateStatus(
            string id,
            [FromBody] UpdateUserStatusDto dto,
            CancellationToken cancellationToken)
        {
            var result = await _authService.UpdateUserStatusAsync(id, dto.IsActive, cancellationToken);
            return FromServiceResult(result);
        }
    }
}
