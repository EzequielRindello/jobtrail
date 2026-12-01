using JobTrail.Api.Contracts.Statistics;
using JobTrail.Api.Extensions;
using JobTrail.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTrail.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/statistics")]
[Produces("application/json")]
public class StatisticsController(StatisticsService statisticsService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<StatisticsResponse>> Get(CancellationToken cancellationToken)
    {
        return Ok(await statisticsService.GetAsync(User.GetUserId(), cancellationToken));
    }
}
