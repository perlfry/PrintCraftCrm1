using Microsoft.AspNetCore.Mvc;

namespace PrintCraft.api.Controllers.Production;

[ApiController]
[Route("api/production/tickets")]
public sealed class ProductionTicketsController : ProductionControllerBase
{
    public ProductionTicketsController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public Task<IActionResult> Get([FromQuery] int staffUserId, CancellationToken cancellationToken) => GetTickets(staffUserId, cancellationToken);

    [HttpPut("{ticketId:int}")]
    public Task<IActionResult> Update(int ticketId, [FromBody] UpdateProductionTicketRequest request, CancellationToken cancellationToken) => UpdateTicket(ticketId, request, cancellationToken);
}