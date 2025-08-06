

using Agora.Models.Domain;
using Agora.Models.Dto;

namespace Agora.Repositories
{
    public interface ICommentRepository
    {
        Task<Comment> CreateCommentAsync (Comment comment);
        Task<Comment?> GetCommentByIdAsync(Guid id);
        Task<GetCommentsDto?> GetAllCommentsFromPostAsync(Guid id, int Page, int PageSize, string Filter, string UserEmail);
        Task<Comment> EditCommentBodyAsync (Guid id, string newBody);
        Task<Comment?> DeleteCommentAsync (Guid id);
        Task<long> PutHandDownOrUp(HandRequestDto handRequestDto, string userEmail);

    }
}
