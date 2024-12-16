using Agora.Data;
using Agora.Models.Domain;
using Agora.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Agora.Repositories
{
    public class ForumRepository : IForumRepository
    {
        private readonly ApiDbContext dbContext;

        public ForumRepository(ApiDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<string> AddUserToForum(Guid id, string userName)
        {
            var ExistingForum = await dbContext.Forums.FirstOrDefaultAsync(x => x.Id == id);
            if (ExistingForum == null)
            {
                throw new Exception("No Forum");
            }
            ExistingForum.Users++;
            if (ExistingForum.UsersList != null && ExistingForum.UsersList.Contains(userName))
            {
                throw new Exception("User arledy in forum");
            }
            if (ExistingForum.UsersList == null) 
            {
                ExistingForum.UsersList = new List<string> { userName };
            }
            else
            {
                ExistingForum.UsersList.Add(userName);
            }
            await dbContext.SaveChangesAsync();
            return userName;
        }
        public async Task<bool> CheckIfUserInForum(Guid id, string username)
        {
            var ExistingForum = await dbContext.Forums.FirstOrDefaultAsync(x => x.Id == id);
            if (ExistingForum == null) {
                throw new Exception("No Forum");
            }
            if (ExistingForum.UsersList != null && ExistingForum.UsersList.Contains(username)) { 
                return true;
            } else { return false; }
        }
        public async Task<string> RemoveUserFromForum(Guid id, string userName)
        {
            var ExistingForum = await dbContext.Forums.FirstOrDefaultAsync(x => x.Id == id);
            if (ExistingForum == null) 
            {
                throw new Exception("No Forum");
            }
            ExistingForum.Users--;

            if (ExistingForum.UsersList != null && !ExistingForum.UsersList.Contains(userName))
            {
                throw new Exception("User not in Forum");
            }
            if (ExistingForum.UsersList == null)
            {
                throw new Exception("Forum has no Users");
            }

            ExistingForum.Users--;
            ExistingForum.UsersList.Remove(userName);
            await dbContext.SaveChangesAsync();
            return userName;
        }

        public async Task<Forum> CreateForum(Forum forum)
        {
            await dbContext.Forums.AddAsync(forum);
            await dbContext.SaveChangesAsync();
            return forum;
        }

        public async Task<Forum> DeleteForum(Guid Id)
        {
            var existingForum = await dbContext.Forums.FirstOrDefaultAsync(x => x.Id == Id);

            if (existingForum == null) 
            {
                throw new Exception("No Forum");
            }

            dbContext.Forums.Remove(existingForum);
            await dbContext.SaveChangesAsync();
            return existingForum;
        }

        public async Task<List<Forum>> GetAllForums()
        {
            var forumsModels = await dbContext.Forums.ToListAsync();
            return forumsModels; 
        }

        public async Task<GetForumDto?> GetById(Guid id, string userEmail)
        {
           var ExistingForum =  await dbContext.Forums.FirstOrDefaultAsync(x => x.Id == id);
            if (ExistingForum == null)
            {
                throw new Exception("No Forum");
            }

            GetForumDto getForumDto = new GetForumDto
            {
                Id = ExistingForum.Id,
                Name = ExistingForum.Name,
                Description = ExistingForum.Description,
                Users = ExistingForum.Users,
                BanerUrl = ExistingForum.BanerUrl,
                MiniatureUrl = ExistingForum.MiniatureUrl,
                CreatedAt = ExistingForum.CreatedAt,
                CreatedByUserId = ExistingForum.CreatedByUserId,
                IsInForum = false,
            };
            if (userEmail != "none") {
                if (ExistingForum.UsersList != null && ExistingForum.UsersList.Contains(userEmail))
                {
                    getForumDto.IsInForum = true;
                }
            }
            return getForumDto;
        }


    }
}
