using Agora.Data;
using Agora.Models.Domain;
using Agora.Models.Dto;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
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

        public async Task<GetCommentsDto?> GetAllCommentsFromPostAsync(Guid id, int Page, int PageSize, string Filter, string UserEmail)
        {
            int skipNumber = Math.Max((Page - 1) * PageSize, 0);

            IQueryable<Comment> query = DbContext.Comments.Where(x => x.PostId == id);

            query = Filter switch
            {
                "ByVotesAscending" => query.OrderBy(x => x.Votes),
                "ByVotesDescending" => query.OrderByDescending(x => x.Votes),
                "ByDateAscending" => query.OrderBy(x => x.CreatedDate),
                "ByDateDescending" => query.OrderByDescending(x => x.CreatedDate),
                _ => query
            };

            var Comments = await query.Skip(skipNumber).Take(PageSize).ToListAsync();

            if (!Comments.Any())
            {
                return new GetCommentsDto
                {
                    Comments = new List<ReturnCommentDto>(),
                    PageSize = PageSize,
                    PageNumber = Page,
                    Filter = Filter
                };
            }

            var userEmails = Comments.Select(c => c.UserEmail).Distinct().ToList();

            var images = await DbContext.Images
                .Where(img => userEmails.Contains(img.UserEmail) && img.FileName=="userprofile")
                .AsNoTracking()
                .ToListAsync();


            var returnComments = Comments.Select(comment => new ReturnCommentDto
            {
                Id = comment.Id,
                Body = comment.Body,
                CreatedDate = comment.CreatedDate,
                UserEmail = comment.UserEmail,
                IsOwner = comment.UserEmail == UserEmail,
                HandsEmails = comment.HandsEmails,
                HandsValue = comment.HandsValue,
                Votes = comment.Votes,
                PostId = comment.PostId,
                Post = comment.Post,
                UserImage = images.FirstOrDefault(img => img.UserEmail == comment.UserEmail)?.FilePath ?? ""
            }).ToList();

            return new GetCommentsDto
            {
                Comments = returnComments,
                PageSize = PageSize,
                PageNumber = Page,
                Filter = Filter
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


        public async Task<long> PutHandDownOrUp(HandRequestDto handRequestDto, string userEmail)
        {
            Comment? ExistingComment = await DbContext.Comments.FirstOrDefaultAsync(x => x.Id == handRequestDto.PostId);
            if (ExistingComment == null) 
            {
                throw new Exception("Post not Found");
            }
            int index = ExistingComment.HandsEmails.IndexOf(userEmail);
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
            ExistingComment.HandsEmails.Add(userEmail);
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
