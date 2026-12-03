
using EventManagementSystem.DTOs;
using EventManagementSystem.Models;
using EventManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagementSystem.Controllers
{
    [Route("api/[controller]")]
    public class EventsController : ApiControllerBase
    {
        private readonly IEventService _eventService;

        public EventsController(IEventService eventService)
        {
            _eventService = eventService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? search,
            [FromQuery] EventCategory? category,
            [FromQuery] EventStatus? status,
            [FromQuery] bool upcomingOnly = false,
            [FromQuery] bool myEventsOnly = false,
            CancellationToken cancellationToken = default)
        {
            var isAdminOrOrganiser = IsAdmin || IsOrganiser;
            var result = await _eventService.GetEventsAsync(
                search,
                category,
                status,
                upcomingOnly,
                CurrentUserId,
                isAdminOrOrganiser,
                myEventsOnly,
                cancellationToken);

            return FromServiceResult(result);
        }

        [HttpGet("{id:int}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        {
            var isAdminOrOrganiser = IsAdmin || IsOrganiser;
            var result = await _eventService.GetByIdAsync(
                id, CurrentUserId, isAdminOrOrganiser, cancellationToken);

            return FromServiceResult(result);
        }

        [HttpPost]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
        public async Task<IActionResult> Create(
            [FromBody] CreateEventDto dto,
            CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();

            var result = await _eventService.CreateAsync(
                dto, CurrentUserId, cancellationToken);

            return FromServiceResult(result, StatusCodes.Status201Created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] UpdateEventDto dto,
            CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();

            var result = await _eventService.UpdateAsync(
                id, dto, CurrentUserId, IsAdmin, cancellationToken);

            return FromServiceResult(result);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();

            var result = await _eventService.DeleteAsync(
                id, CurrentUserId, IsAdmin, cancellationToken);

            return FromServiceResult(result);
        }

        [HttpPatch("{id:int}/publish")]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
        public async Task<IActionResult> Publish(int id, CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();

            var result = await _eventService.PublishAsync(
                id, CurrentUserId, IsAdmin, cancellationToken);

            return FromServiceResult(result);
        }

        // Unpublish: Published event ko wapas Draft banata hai.
        [HttpPatch("{id:int}/unpublish")]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
        public async Task<IActionResult> Unpublish(
            int id,
            CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();

            var result = await _eventService.UnpublishAsync(
                id, CurrentUserId, IsAdmin, cancellationToken);

            return FromServiceResult(result);
        }

        [HttpPatch("{id:int}/cancel")]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
        public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();

            var result = await _eventService.CancelAsync(
                id, CurrentUserId, IsAdmin, cancellationToken);

            return FromServiceResult(result);
        }

        [HttpPatch("{id:int}/complete")]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
        public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();

            var result = await _eventService.CompleteAsync(
                id, CurrentUserId, IsAdmin, cancellationToken);

            return FromServiceResult(result);
        }
    }
}
