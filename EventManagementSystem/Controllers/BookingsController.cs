using EventManagementSystem.DTOs;
using EventManagementSystem.Models;
using EventManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagementSystem.Controllers
{
    [Route("api/[controller]")]
    [Authorize]
    public class BookingsController : ApiControllerBase
    {
        private readonly IBookingService _bookingService;

        public BookingsController(IBookingService bookingService)
        {
            _bookingService = bookingService;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateBookingDto dto, CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();
            var result = await _bookingService.CreateBookingAsync(dto, CurrentUserId, cancellationToken);
            return FromServiceResult(result, StatusCodes.Status201Created);
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyBookings(CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();
            var result = await _bookingService.GetMyBookingsAsync(CurrentUserId, cancellationToken);
            return FromServiceResult(result);
        }

        [HttpGet("event/{eventId:int}")]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
        public async Task<IActionResult> GetEventBookings(int eventId, CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();
            var result = await _bookingService.GetEventBookingsAsync(eventId, CurrentUserId, IsAdmin, cancellationToken);
            return FromServiceResult(result);
        }

        [HttpPost("{id:int}/cancel")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();
            var result = await _bookingService.CancelBookingAsync(id, CurrentUserId, IsAdmin, IsOrganiser, cancellationToken);
            return FromServiceResult(result);
        }

        [HttpPatch("{id:int}/attend")]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
        public async Task<IActionResult> MarkAttended(int id, CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();
            var result = await _bookingService.MarkAttendedAsync(id, CurrentUserId, IsAdmin, cancellationToken);
            return FromServiceResult(result);
        }
    }
}
