using Agora.Data;
using Agora.Models.Domain;
using Agora.Models.Dto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Agora.Repositories
{
    public class ForumRepository : IForumRepository
    {
        private readonly ApiDbContext dbContext;
        private readonly IMemoryCache _cache;
        private readonly ILogger<ForumRepository> _logger;

        public ForumRepository(ApiDbContext dbContext, IMemoryCache cache, ILogger<ForumRepository> logger)
        {
            this.dbContext = dbContext;
            _cache = cache;
            _logger = logger;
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

        public async Task<string> AddBannerToForum(Guid id, string bannerUrl)
        {
            var ExistingForum = await dbContext.Forums.FirstOrDefaultAsync(x => x.Id == id);
            if (ExistingForum == null)
            {
                throw new Exception("No Forum");
            }
            ExistingForum.BannerUrl = bannerUrl;
            await dbContext.SaveChangesAsync();
            return bannerUrl;
        }

        public async Task<string> AddMiniatureToForum(Guid id, string miniatureUrl)
        {
            var ExistingForum = await dbContext.Forums.FirstOrDefaultAsync(x => x.Id == id);
            if(ExistingForum == null)
            {
                throw new Exception("No Forum");
            }
            ExistingForum.MiniatureUrl = miniatureUrl;
            await dbContext.SaveChangesAsync();
            return miniatureUrl;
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
            _cache.Remove($"forum_{existingForum.Id}");
            _cache.Remove("all_forums");
            _logger.LogInformation($"Cache usunięty dla forum: {existingForum.Id}");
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
                throw new KeyNotFoundException("No Forum");
            }

            GetForumDto getForumDto = new GetForumDto
            {
                Id = ExistingForum.Id,
                Name = ExistingForum.Name,
                Description = ExistingForum.Description,
                Users = ExistingForum.Users,
                BannerUrl = ExistingForum.BannerUrl,
                MiniatureUrl = ExistingForum.MiniatureUrl,
                CreatedAt = ExistingForum.CreatedAt,
                CreatedByUserId = ExistingForum.CreatedByUserId,
                IsInForum = false,
            };
            if (userEmail != "none" || userEmail != "-") {
                if (ExistingForum.UsersList != null && ExistingForum.UsersList.Contains(userEmail))
                {
                    getForumDto.IsInForum = true;
                }
            }

            return getForumDto;
        }

        public async Task<List<ReturnUserForums>> ReturnUserForums(Guid[] forumIds)
        {
            if (forumIds == null || forumIds.Length == 0)
            {
                throw new Exception("No Forum IDs provided.");
            }

            var forums = await dbContext.Forums
                .Where(x => forumIds.Contains(x.Id))
                .ToListAsync();

            var returnUserForumsDto = forums
                .Select(forum => new ReturnUserForums
                {
                    ForumId = forum.Id,
                    ForumName = forum.Name
                })
                .ToList();

            if (returnUserForumsDto.Count == 0)
            {
                throw new Exception("No forums found.");
            }

            return returnUserForumsDto;
        }

        public async Task<List<GetSearchResoultsDto>> ReturnSearchResoults(string searchQuery)
        {
            List<GetSearchResoultsDto> results = await dbContext.Forums
                .Where(f => f.Name.Contains(searchQuery))
                .Select(f => new GetSearchResoultsDto
                {
                    ForumId = f.Id,
                    ForumName = f.Name
                })
                .ToListAsync();

            return results;
        }

    }
}
