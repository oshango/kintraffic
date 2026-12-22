using KinTraffic.Api.DTOs.Audit;
using KinTraffic.Api.Services.Audit;
using KinTraffic.Api.Services.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KinTraffic.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuditController : ControllerBase
{
    private readonly AuditService _service;

    public AuditController(AuditService service)
    {
        _service = service;
    }

    [HttpGet("logs")]
    [Authorize(Policy = ApiPermissions.AuditRead)]
    public async Task<ActionResult<IEnumerable<AuditLogDto>>> GetLogs(CancellationToken cancellationToken) =>
        Ok(await _service.GetLogsAsync(cancellationToken));
}
