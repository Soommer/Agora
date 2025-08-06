using Agora.Models.Domain;
using Microsoft.AspNetCore.Identity;

namespace Agora.Data
{
    public class ApplicationUser: IdentityUser
    {
        public List<Guid> LikedAgoras { get; set; } = new List<Guid>();
        public List<Guid> LikedPosts { get; set; } = new List<Guid>();
        public List<Guid> LikedComments { get; set; } = new List<Guid>();
        public Guid? ImageId {  get; set; }
        public string? RefreshToken { get; set; } 
        public DateTime? RefreshTokenExpiry { get; set; } 
    }
}
