using c___Api_Example.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace c___Api_Example.Controllers;

[ApiController]
[AllowAnonymous]
public class JwksController : ControllerBase
{
    private readonly JwtKeyProvider _keyProvider;

    public JwksController(JwtKeyProvider keyProvider)
    {
        _keyProvider = keyProvider;
    }

    [HttpGet("/.well-known/jwks.json")]
    [HttpGet("/api/.well-known/jwks.json")]
    public IActionResult GetJwks()
    {
        Response.Headers.CacheControl = "public, max-age=300";
        return Ok(new { keys = new[] { _keyProvider.PublicJwk } });
    }
}
