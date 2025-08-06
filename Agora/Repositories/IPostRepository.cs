using Agora.Models.Domain;
using Agora.Models.Dto;

namespace Agora.Repositories
{
    public interface IPostRepository
    {
        Task<GetPostsDto> GetAllPostsByVotes(Guid forumId, int Page, int PageSize, string Filter, string userEmail); 
        Task<PostReturn> GetPostByIdAsync(Guid Id, string UserEmail); 
        Task<Post> CreatePostAsync(Post post); 
        Task<Post> DeletePost(Guid PostId);
        Task<Post> EditPostBody(Guid Id, string newBody);
        Task<long> PutHandDownOrUp(HandRequestDto handRequestDto, string userEmail);
        Task<Post> AddImage(Guid PostId, Guid ImageId);
    }
}
