using System.Security.Cryptography;
using System.Text;
using c___Api_Example.Application.Dtos;
using c___Api_Example.repository.Interfaces;
using IbpvDtos.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace c___Api_Example.Controllers;

[ApiController]
[Route("api/internal/users")]
[AllowAnonymous]
public class InternalAccessController : ControllerBase
{
    private readonly IUsuarioRepositorio _repoUser;
    private readonly IConfiguration _configuration;

    public InternalAccessController(IUsuarioRepositorio repoUser, IConfiguration configuration)
    {
        _repoUser = repoUser;
        _configuration = configuration;
    }

    [HttpGet("{id:int}/access")]
    public async Task<ActionResult<InternalUserAccessDto>> GetUserAccess(int id)
    {
        var expectedKey = _configuration["AmbienteVar:internalServiceKey"];
        if (string.IsNullOrWhiteSpace(expectedKey))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var providedKey = Request.Headers["X-Service-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(providedKey))
        {
            return Unauthorized();
        }

        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(expectedKey));
        var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(providedKey));
        if (!CryptographicOperations.FixedTimeEquals(expectedHash, providedHash))
        {
            return Unauthorized();
        }

        var user = await _repoUser.GetUserById(id);
        if (user is null)
        {
            return NotFound();
        }

        bool active = user.Rule != EnumRole.inativo && user.Rule != EnumRole.pending;

        return Ok(new InternalUserAccessDto
        {
            Id = user.Id,
            Nome = user.Nome ?? string.Empty,
            Email = user.Email ?? string.Empty,
            Role = user.Rule?.ToString() ?? string.Empty,
            Active = active,
            AlarmAuth = user.alarmAuth,
        });
    }
}
