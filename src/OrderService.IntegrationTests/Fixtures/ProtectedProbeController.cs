using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace OrderService.IntegrationTests.Fixtures;

/// <summary>Sem atributo de autorização: vale a fallback policy da Api.</summary>
[ApiController]
[ApiVersionNeutral]
[Route("tests/probe")]
public sealed class ProtectedProbeController : ControllerBase
{
    public const string Route = "/tests/probe";

    [HttpGet]
    public IActionResult Get() => Ok(User.Identity!.Name);
}
