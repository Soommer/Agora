using Agora.Data;
using Microsoft.AspNetCore.Identity;

namespace Agora.Repositories
{
    public interface ITokenRepository
    {
        string CreateJwtToken(IdentityUser user, List<string> roles);

        Task<string>GenerateRefreshTokenAsync(ApplicationUser user);

        Task<ApplicationUser?> ValidateRefreshTokenAsync(string refreshToken);
    }
}
