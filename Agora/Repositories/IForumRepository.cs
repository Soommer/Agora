using Agora.Models.Domain;
using Agora.Models.Dto;

namespace Agora.Repositories
{
    public interface IForumRepository
    {
        Task<List<Forum>> GetAllForums();
        Task<GetForumDto?> GetById(Guid id, string userEmail);
        Task<List<GetSearchResoultsDto>> ReturnSearchResoults(string searchQuery);
        Task<Forum> CreateForum(Forum forum);
        Task<bool> CheckIfUserInForum(Guid id, string username);
        Task<Forum> DeleteForum(Guid Id);
        Task<string> AddUserToForum(Guid id, string userName);
        Task<string> RemoveUserFromForum(Guid id, string userName);
        Task<string> AddBannerToForum(Guid id, string bannerUrl);
        Task<string> AddMiniatureToForum(Guid id, string miniatureUrl);
        Task<List<ReturnUserForums>> ReturnUserForums(Guid[] forumIds);
    }
}
