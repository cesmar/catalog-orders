using CatalogOrders.Application.Abstractions.Authentication;
using CatalogOrders.Application.Abstractions.Persistence;
using CatalogOrders.Application.Abstractions.Results;
using Microsoft.EntityFrameworkCore;

namespace CatalogOrders.Application.Auth;

public interface IAuthService
{
    Task<Result<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
}

public sealed class AuthService(
    IApplicationDbContext db,
    IPasswordHasher passwordHasher,
    ITokenService tokenService) : IAuthService
{
    public async Task<Result<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await db.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.UserName == request.UserName, cancellationToken);

        // Always verify, even for an unknown user, and answer the same error in every case.
        var passwordMatches = passwordHasher.Verify(request.Password, user?.PasswordHash);

        if (user is null || !user.IsActive || !passwordMatches)
            return Error.Unauthorized("auth.invalid-credentials", "Usuario o contraseña incorrectos");

        var token = tokenService.CreateToken(user, user.Role.Name);

        return Result<LoginResponse>.Success(new LoginResponse(
            token.Value,
            token.ExpiresAt,
            new UserDto(user.UserName, user.FullName, user.Role.Name)));
    }
}
