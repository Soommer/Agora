using Agora.Data;
using Agora.Models.Domain;
using Agora.Models.Dto;
using Microsoft.EntityFrameworkCore;
using System.Runtime.CompilerServices;

namespace Agora.Repositories
{
    public class CommentRepository : ICommentRepository
    {

        private readonly ApiDbContext DbContext;
        public CommentRepository(ApiDbContext dbContext)
        {
            DbContext = dbContext;
        }

        public async Task<Image?> GetImageForUserEmail(string email)
        {
            var image = await DbContext.Images.FirstOrDefaultAsync(x => x.UserEmail == email);
            return image;
        }
       
        public async Task<Comment> CreateCommentAsync(Comment comment)
        {
            await DbContext.Comments.AddAsync(comment);
            await DbContext.SaveChangesAsync();
            return comment;
        }

        public async Task<Comment?> DeleteCommentAsync(Guid id)
        {
            var comment = await DbContext.Comments.FirstOrDefaultAsync(c => c.Id == id);
            if(comment == null)
            {
                throw new Exception("No coment to Delete");
            }
            DbContext.Comments.Remove(comment);
            await DbContext.SaveChangesAsync();
            return comment;
        }

        public async Task<Comment> EditCommentBodyAsync(Guid id, string newBody)
        {
            var existingComment = await DbContext.Comments.FirstOrDefaultAsync(c => c.Id == id);
            if(existingComment == null)
            {
                throw new Exception("No Comment to Edit");
            }
            existingComment.Body = newBody;
            await DbContext.SaveChangesAsync();
            return existingComment;
        }

        public async Task<GetCommentsDto?> GetAllCommentsFromPostAsync(Guid id, int Page, int PageSize, string Filter)
        {
            int skipNumber; 
            if (Page == 1)
            {
                skipNumber = 0;
            } else
            {
                skipNumber = Page - 1 * PageSize;
            }
            int postCount = await DbContext.Comments.CountAsync();
            if (skipNumber >= postCount)
            {
                skipNumber = postCount - 1;
            }
            List<Comment>? Comments;
            switch (Filter)
            {
                // ToDo 
                case "ByVotesAscending":
                    Comments = await DbContext.Comments.Where(x => x.PostId == id).OrderByDescending(s => s.Votes).Skip(skipNumber).Take(PageSize).ToListAsync();
                    Comments.Reverse();
                    break;
                case "ByVotesDescending":
                    Comments = await DbContext.Comments.Where(x => x.PostId == id).OrderByDescending(s => s.Votes).Skip(skipNumber).Take(PageSize).ToListAsync();
                    break;
                case "ByNewest":
                    Comments = await DbContext.Comments.Where(x => x.PostId == id).OrderByDescending(s => s.CreatedDate).Skip(skipNumber).Take(PageSize).ToListAsync();
                    break;
                default:
                    Comments = null;
                    break;
            }
            if (Comments == null || Comments.Count == 0)
            {
                throw new Exception("No Comments");
            }
            var Images = new List<Image?>();
            foreach (var comment in Comments) 
            {
                var img = await GetImageForUserEmail(comment.UserEmail);
                Images.Add(img);
            }
            return new GetCommentsDto
            {
                Comments = Comments,
                Images = Images,
                PageSize = PageSize,
                PageNumber = Page,
                Filter = Filter,
            };
        }

        public async Task<Comment?> GetCommentByIdAsync(Guid id)
        {
            var comment = await DbContext.Comments.FirstOrDefaultAsync(x => x.Id == id);
            if (comment == null)
            {
                throw new Exception("No Comment");
            }
            return comment;
        }


        public async Task<long> PutHandDownOrUp(HandRequestDto handRequestDto)
        {
            Comment? ExistingComment = await DbContext.Comments.FirstOrDefaultAsync(x => x.Id == handRequestDto.PostId);
            if (ExistingComment == null) 
            {
                throw new Exception("Post not Found");
            }
            int index = ExistingComment.HandsEmails.IndexOf(handRequestDto.UserEmail);
            if(index >= 0) 
            {
                if (ExistingComment.HandsValue[index] == handRequestDto.UpOrDown)
                {
                    throw new Exception("User Arledy Voted on This");
                }
                else
                {
                    ExistingComment.HandsValue[index] = handRequestDto.UpOrDown;
                    if (handRequestDto.UpOrDown == true)
                    {
                        ExistingComment.Votes = ExistingComment.Votes + 1;
                    }
                    else
                    {
                        ExistingComment.Votes = ExistingComment.Votes - 1;
                    }
                    await DbContext.SaveChangesAsync();
                    return ExistingComment.Votes;
                }
            }
            ExistingComment.HandsEmails.Add(handRequestDto.UserEmail);
            ExistingComment.HandsValue.Add(handRequestDto.UpOrDown);
            if(handRequestDto.UpOrDown == true)
            {
                ExistingComment.Votes = ExistingComment.Votes + 1;
            }
            else
            {
                ExistingComment.Votes = ExistingComment.Votes - 1;
            }
            await DbContext.SaveChangesAsync();
            return ExistingComment.Votes;
        }
    }
}
