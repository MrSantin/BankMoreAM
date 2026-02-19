
using BankMore.JwtExtensions.Security.Models;
using System.Security.Claims;

namespace BankMore.JwtExtensions.Security;

public interface ITokenService 
{
    TokenResult GenerateToken(Guid accountId);
    ClaimsPrincipal GetPrincipalFromExpiredToken(string token);
}
