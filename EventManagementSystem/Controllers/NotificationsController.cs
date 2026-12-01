using EventManagementSystem.Models;
using EventManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagementSystem.Controllers
{
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationsController : ApiControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMy([FromQuery] bool unreadOnly = false, CancellationToken cancellationToken = default)
        {
            if (CurrentUserId is null) return Unauthorized();
            var result = await _notificationService.GetMyNotificationsAsync(CurrentUserId, unreadOnly, cancellationToken);
            return FromServiceResult(result);
        }

        [HttpPatch("{id:int}/read")]
        public async Task<IActionResult> MarkAsRead(int id, CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();
            var result = await _notificationService.MarkAsReadAsync(id, CurrentUserId, cancellationToken);
            return FromServiceResult(result);
        }

        [HttpPost("reminders/{eventId:int}")]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
        public async Task<IActionResult> SendReminders(int eventId, CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();
            var result = await _notificationService.SendEventRemindersAsync(eventId, CurrentUserId, IsAdmin, cancellationToken);
            return FromServiceResult(result);
        }
    }
}
