using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Agora.Data
{
    public class AgoraUsersDbContext : IdentityDbContext<ApplicationUser>
    {
        public AgoraUsersDbContext(DbContextOptions<AgoraUsersDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            var adminRoleId = "4248b9bb-d6a5-4b96-969b-05462f09e493";
            var userRoleId = "3189d5e1-90c1-4ddb-b39f-5bbd43318d89";

            var roles = new List<IdentityRole>
            {
                new IdentityRole
                {
                    Id = adminRoleId,
                    ConcurrencyStamp = adminRoleId,
                    Name = "Admin",
                    NormalizedName = "Admin".ToUpper()
                },
                new IdentityRole 
                {
                    Id=userRoleId,
                    ConcurrencyStamp=userRoleId,
                    Name = "User",
                    NormalizedName = "User".ToUpper(),
                }
            };

            builder.Entity<IdentityRole>().HasData(roles);
        }
    }
}
