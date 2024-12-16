using Agora.Models.Domain;
using Microsoft.EntityFrameworkCore;


namespace Agora.Data
{
    public class ApiDbContext : DbContext
        {
            public ApiDbContext(DbContextOptions<ApiDbContext> options) : base(options) { }

            public DbSet<Forum> Forums { get; set; }
            public DbSet<Post> Posts { get; set; }
            public DbSet<Comment> Comments {  get; set; } 
            public DbSet<Image> Images { get; set; }
        }
    
}
