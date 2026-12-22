using KinTraffic.Api.DTOs.Inventory;
using KinTraffic.Api.Services.Inventory;
using KinTraffic.Api.Services.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KinTraffic.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{
    private readonly InventoryService _service;

    public InventoryController(InventoryService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = ApiPermissions.InventoryRead)]
    public async Task<ActionResult<IEnumerable<InventoryItemDto>>> GetInventory(CancellationToken cancellationToken) =>
        Ok(await _service.GetInventoryAsync(cancellationToken));
}
