using KinTraffic.Api.DTOs.Assets;
using KinTraffic.Api.Services.Assets;
using KinTraffic.Api.Services.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KinTraffic.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Route("api/assets")]
public class AssetController : ControllerBase
{
    private readonly AssetService _service;

    public AssetController(AssetService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = ApiPermissions.AssetsRead)]
    public async Task<ActionResult<IEnumerable<AssetDto>>> GetAssets(CancellationToken cancellationToken) =>
        Ok(await _service.GetAssetsAsync(cancellationToken));
}
