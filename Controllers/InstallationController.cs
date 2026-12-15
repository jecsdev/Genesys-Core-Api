using Genesis_Core_Api.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Genesis_Core_Api.Controllers;

[ApiController]
[Route("api/installation")]
public sealed class InstallationController(IOptions<InstallationOptions> installation) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Get() => Ok(new
    {
        companyMode = installation.Value.Companies.ToString(),
        dependentsEnabled = installation.Value.DependentsEnabled
    });
}
