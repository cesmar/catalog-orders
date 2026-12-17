using System.Security.Claims;
using CatalogOrders.Api.Extensions;
using CatalogOrders.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogOrders.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await authService.LoginAsync(request, cancellationToken));

    /// <summary>Current user, read from the token claims.</summary>
    [HttpGet("me")]
    public IActionResult Me() => Ok(new UserDto(
        User.FindFirstValue("unique_name")!,
        User.FindFirstValue("name")!,
        User.FindFirstValue("role")!));
}
