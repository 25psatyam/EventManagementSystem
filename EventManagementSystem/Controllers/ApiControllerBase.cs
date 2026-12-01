using System.Security.Claims;
using EventManagementSystem.Common;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace EventManagementSystem.Controllers
{
    [ApiController]
    public abstract class ApiControllerBase : ControllerBase
    {
        protected string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        protected bool IsAdmin => User.IsInRole(AppRoles.Admin);

        protected bool IsOrganiser => User.IsInRole(AppRoles.Organiser);

        protected IActionResult FromServiceResult<T>(ServiceResult<T> result, int successStatusCode = StatusCodes.Status200OK)
        {
            if (result.Succeeded)
            {
                return StatusCode(successStatusCode, result.Data);
            }

            var payload = new { message = result.ErrorMessage };
            return result.ErrorType switch
            {
                ServiceErrorType.NotFound => NotFound(payload),
                ServiceErrorType.Forbidden => StatusCode(StatusCodes.Status403Forbidden, payload),
                ServiceErrorType.Conflict => Conflict(payload),
                ServiceErrorType.Unauthorized => Unauthorized(payload),
                _ => BadRequest(payload)
            };
        }
    }
}
