using Agora.Models.Domain;
using Agora.Models.Dto;

namespace Agora.Repositories
{
    public interface IPostRepository
    {
        Task<GetPostsDto> GetAllPostsByVotes(Guid forumId, int Page, int PageSize, string Filter); 
        Task<Post> GetPostByIdAsync(Guid Id); 
        Task<Post> CreatePostAsync(Post post); //OK
        Task<Post> DeletePost(Guid PostId);
        Task<Post> EditPostBody(Guid Id, string newBody);
        Task<long> PutHandDownOrUp(HandRequestDto handRequestDto);
    }
}
