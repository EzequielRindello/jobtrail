using JobTrail.Api.Contracts.Reminders;
using JobTrail.Api.Extensions;
using JobTrail.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTrail.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/reminders")]
[Produces("application/json")]
public class RemindersController(ReminderService reminderService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ReminderResponse>>> Search(CancellationToken cancellationToken)
    {
        return Ok(await reminderService.SearchAsync(User.GetUserId(), cancellationToken));
    }

    [HttpPut("{applicationId:guid}/done")]
    public async Task<IActionResult> MarkDone(Guid applicationId, CancellationToken cancellationToken)
    {
        await reminderService.MarkDoneAsync(User.GetUserId(), applicationId, cancellationToken);
        return NoContent();
    }
}
