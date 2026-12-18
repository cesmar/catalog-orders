using System.Security.Claims;
using CatalogOrders.Api.Extensions;
using CatalogOrders.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogOrders.Api.Controllers;

/// <summary>Autenticación.</summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    /// <summary>Inicia sesión y devuelve un token JWT.</summary>
    /// <response code="200">Token, fecha de expiración y datos del usuario.</response>
    /// <response code="400">Faltan datos o superan la longitud permitida.</response>
    /// <response code="401">Usuario o contraseña incorrectos.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await authService.LoginAsync(request, cancellationToken));

    /// <summary>Devuelve el usuario del token.</summary>
    /// <response code="200">Usuario actual.</response>
    /// <response code="401">Sin token válido.</response>
    [HttpGet("me")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public IActionResult Me() => Ok(new UserDto(
        User.FindFirstValue("unique_name")!,
        User.FindFirstValue("name")!,
        User.FindFirstValue("role")!));
}
