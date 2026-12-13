using OrderService.Application.Abstractions;
using OrderService.Domain.Enums;
using OrderService.Infrastructure.Security;

namespace OrderService.Api.Authentication;

internal sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private System.Security.Claims.ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAdmin => Principal?.IsInRole(nameof(UserRole.Admin)) == true;

    public Guid? CustomerId =>
        Guid.TryParse(Principal?.FindFirst(JwtTokenService.CustomerIdClaim)?.Value, out var id) ? id : null;
}
