using Microsoft.AspNetCore.Mvc;

namespace PrintCraft.api.Controllers.Admin;

[ApiController]
[Route("api/admin/lookups")]
public sealed class AdminLookupsController : AdminControllerBase
{
    public AdminLookupsController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetLookups([FromQuery] int adminUserId, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            return Ok(await QueryAsync(actor.Connection, "SELECT BranchId,BranchName FROM dbo.Branches WHERE Status=N'Active' ORDER BY BranchName", cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Admin lookups could not be loaded"); }
    }
}
