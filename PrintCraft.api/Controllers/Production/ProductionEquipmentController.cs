using Microsoft.AspNetCore.Mvc;

namespace PrintCraft.api.Controllers.Production;

[ApiController]
[Route("api/production/equipment")]
public sealed class ProductionEquipmentController : ProductionControllerBase
{
    public ProductionEquipmentController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public Task<IActionResult> Get([FromQuery] int staffUserId, CancellationToken cancellationToken) => GetEquipment(staffUserId, cancellationToken);

    [HttpPut("{equipmentId:int}")]
    public Task<IActionResult> Update(int equipmentId, [FromBody] UpdateProductionEquipmentRequest request, CancellationToken cancellationToken) => UpdateEquipment(equipmentId, request, cancellationToken);
}