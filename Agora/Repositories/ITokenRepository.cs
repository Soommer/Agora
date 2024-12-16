using Microsoft.AspNetCore.Identity;

namespace Agora.Repositories
{
    public interface ITokenRepository
    {
        string CreateJwtToken(IdentityUser user, List<string> roles);
    }
}
