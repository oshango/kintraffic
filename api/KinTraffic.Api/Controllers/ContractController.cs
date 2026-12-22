using KinTraffic.Api.DTOs.Contracts;
using KinTraffic.Api.Services.Contracts;
using KinTraffic.Api.Services.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KinTraffic.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContractController : ControllerBase
{
    private readonly ContractService _service;

    public ContractController(ContractService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = ApiPermissions.ContractsRead)]
    public async Task<ActionResult<IEnumerable<ContractDto>>> GetContracts(CancellationToken cancellationToken) =>
        Ok(await _service.GetContractsAsync(cancellationToken));
}
