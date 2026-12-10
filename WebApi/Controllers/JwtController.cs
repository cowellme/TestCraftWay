using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using WebApi.Authentication;

namespace WebApi.Controllers;

[ApiController]
[Route("[controller]")]
public class JwtController(DevelopmentJwtIssuer? issuer = null) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [DisableCors]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public ActionResult<Dictionary<string, string>> CreateTokens()
    {
        var remoteAddress = HttpContext.Connection.RemoteIpAddress;
        if (issuer is null || remoteAddress is null || !IPAddress.IsLoopback(remoteAddress))
            return NotFound();

        return Enum.GetValues<EmployeeRole>()
            .ToDictionary(role => role.ToString(), issuer.CreateToken);
    }
}
