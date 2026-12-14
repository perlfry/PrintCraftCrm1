using Microsoft.AspNetCore.Mvc;

namespace PrintCraft.api.Controllers.Production;

[ApiController]
[Route("api/production/dashboard")]
public sealed class ProductionDashboardController : ProductionControllerBase
{
    public ProductionDashboardController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public Task<IActionResult> Get([FromQuery] int staffUserId, CancellationToken cancellationToken) => GetDashboard(staffUserId, cancellationToken);
}