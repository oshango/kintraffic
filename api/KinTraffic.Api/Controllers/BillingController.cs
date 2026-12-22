using KinTraffic.Api.DTOs.Billing;
using KinTraffic.Api.Services.Billing;
using KinTraffic.Api.Services.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KinTraffic.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BillingController : ControllerBase
{
    private readonly BillingService _service;

    public BillingController(BillingService service)
    {
        _service = service;
    }

    [HttpGet("invoices")]
    [Authorize(Policy = ApiPermissions.BillingRead)]
    public async Task<ActionResult<IEnumerable<InvoiceDto>>> GetInvoices(CancellationToken cancellationToken) =>
        Ok(await _service.GetInvoicesAsync(cancellationToken));
}
