using EventManagementSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagementSystem.Controllers
{
    [Route("api/[controller]")]
    public class HealthController : ControllerBase
    {
        private readonly AppDbContext _dbContext;

        public HealthController(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Check(CancellationToken cancellationToken)
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            var payload = new
            {
                status = canConnect ? "Healthy" : "Degraded",
                database = canConnect ? "Connected" : "Unreachable",
                timestampUtc = DateTime.UtcNow
            };

            return canConnect ? Ok(payload) : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
        }
    }
}
