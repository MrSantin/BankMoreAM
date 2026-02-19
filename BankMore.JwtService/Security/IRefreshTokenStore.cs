
using BankMore.JwtExtensions.Security.Models;

namespace BankMore.JwtExtensions.Security;

public interface IRefreshTokenStore 
{
    Task SaveAsync(RefreshToken refreshToken, CancellationToken ct);
    Task<RefreshToken?> GetAsync(string refreshToken, CancellationToken ct);
    Task RevokeAsync(string refreshToken, CancellationToken ct);
}
