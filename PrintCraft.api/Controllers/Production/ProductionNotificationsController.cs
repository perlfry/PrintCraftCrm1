using Microsoft.AspNetCore.Mvc;

namespace PrintCraft.api.Controllers.Production;

[ApiController]
[Route("api/production/notifications")]
public sealed class ProductionNotificationsController : ProductionControllerBase
{
    public ProductionNotificationsController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public Task<IActionResult> Get([FromQuery] int staffUserId, [FromQuery] string? search, CancellationToken cancellationToken) => GetNotifications(staffUserId, search, cancellationToken);

    [HttpPost]
    public Task<IActionResult> Send([FromBody] SendProductionNotificationRequest request, CancellationToken cancellationToken) => SendNotification(request, cancellationToken);
}