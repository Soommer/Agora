using Agora.Models.Domain;
using Agora.Models.Dto;

namespace Agora.Repositories
{
    public interface IForumRepository
    {
        Task<List<Forum>> GetAllForums();
        Task<GetForumDto?> GetById(Guid id, string userEmail);
            
        Task<Forum> CreateForum(Forum forum);
        Task<bool> CheckIfUserInForum(Guid id, string username);
        Task<Forum> DeleteForum(Guid Id);
        Task<string> AddUserToForum(Guid id, string userName);
        Task<string> RemoveUserFromForum(Guid id, string userName);
    }
}
