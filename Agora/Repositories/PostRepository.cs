using Agora.Data;
using Agora.Models.Domain;
using Agora.Models.Dto;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace Agora.Repositories
{
    public class PostRepository : IPostRepository
    {
        private readonly ApiDbContext DbContext;
        public PostRepository(ApiDbContext dbContext)
        {
            DbContext = dbContext;
        }



        public async Task<Post> CreatePostAsync(Post Post)
        {
            await DbContext.Posts.AddAsync(Post);
            await DbContext.SaveChangesAsync();
            return Post;
        }

        public async Task<Post> DeletePost(Guid PostId)
        {
            var ExistingPost = await DbContext.Posts.FirstOrDefaultAsync(x => x.Id == PostId);
            if (ExistingPost == null)
            {
                throw new Exception("No Post");
            }

            DbContext.Posts.Remove(ExistingPost);
            await DbContext.SaveChangesAsync();
            return ExistingPost;
        }

        public async Task<Post> EditPostBody(Guid Id ,string NewBody)
        {
            var ExistingPost = await DbContext.Posts.FirstOrDefaultAsync(x => x.Id == Id);
            if (ExistingPost == null) 
            {
                throw new Exception("No Post");
            }
            ExistingPost.Body = NewBody;
            await DbContext.SaveChangesAsync();
            return ExistingPost;
        }

        public async Task<Post> AddImage(Guid PostId, Guid ImageId)
        {
            var ExistingPost = await DbContext.Posts.FirstOrDefaultAsync(x => x.Id == PostId);
            if (ExistingPost == null)
            {
                throw new Exception("No Post");
            }
            ExistingPost.ImageId = ImageId;
            await DbContext.SaveChangesAsync();
            return ExistingPost;
        }

        public async Task<GetPostsDto> GetAllPostsByVotes(Guid forumId, int Page, int PageSize, string Filter, string userEmail)
        {
            Guid propGuid = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6");
            int skipNumber = Math.Max((Page - 1) * PageSize, 0);

            IQueryable<Post> query = DbContext.Posts.Include(p => p.Forum);
            if (forumId != propGuid)
            {
                query = query.Where(p => p.ForumId == forumId);
            }

            query = Filter switch
            {
                "ByVotesAscending" => query.OrderBy(x => x.Votes),
                "ByVotesDescending" => query.OrderByDescending(x => x.Votes),
                "ByDateAscending" => query.OrderBy(x => x.CreatedDate),
                "ByDateDescending" => query.OrderByDescending(x => x.CreatedDate),
                _ => query
            };

            var posts = await query.Skip(skipNumber).Take(PageSize).ToListAsync();

        
            var postsToReturn = posts.Select(post => new PostReturn
            {
                Id = post.Id,
                Title = post.Title,
                Body = post.Body,
                CreatedDate = post.CreatedDate,
                UserName = post.UserName,
                isOwner = post.UserName == userEmail,
                HandsEmails = post.HandsEmails,
                HandsValues = post.HandsValues,
                Votes = post.Votes,
                ForumId = post.ForumId,
                ForumName = post.Forum?.Name,
                ImageId = post.ImageId,
                Image = post.Image,
            }).ToList();

            return new GetPostsDto
            {
                Posts = postsToReturn,
                PageNumber = Page,
                PageSize = PageSize
            };
        }


        public async Task<PostReturn> GetPostByIdAsync(Guid Id, string UserEmail)
        {
            var ExistingPost = await DbContext.Posts.FirstOrDefaultAsync(x => x.Id == Id);

            if (ExistingPost == null)
            {
                throw new Exception("No Post");
            }
            Forum? forum = await DbContext.Forums.FirstOrDefaultAsync(x => x.Id == ExistingPost.ForumId);

            PostReturn postReturn = new()
            {
                Id = ExistingPost.Id,
                Title = ExistingPost.Title,
                Body = ExistingPost.Body,
                CreatedDate = ExistingPost.CreatedDate, 
                UserName = ExistingPost.UserName,
                isOwner = ExistingPost.UserName == UserEmail,
                HandsEmails = ExistingPost.HandsEmails,
                HandsValues = ExistingPost.HandsValues,
                Votes = ExistingPost.Votes,
                ImageId = ExistingPost.ImageId,
                ForumId = ExistingPost.ForumId,
                ForumName = forum.Name,
                UserImage = ""
            };

            if (postReturn == null)
            {
                throw new KeyNotFoundException("Post not found");
            }
            return postReturn;
        }

        public async Task<long> PutHandDownOrUp(HandRequestDto handRequestDto, string userEmail)
        {
            Post? ExistingPost = await DbContext.Posts.FirstOrDefaultAsync(x => x.Id == handRequestDto.PostId);
            if (ExistingPost == null)
            {
                throw new Exception("Post not Found");
            }
            int index = ExistingPost.HandsEmails.IndexOf(userEmail);
            if (index >= 0)
            {
                if (ExistingPost.HandsValues[index] == handRequestDto.UpOrDown)
                {
                    throw new Exception("User Arleady Voted on This");
                }
                else
                {
                    ExistingPost.HandsValues[index] = handRequestDto.UpOrDown;
                    if (handRequestDto.UpOrDown == true)
                    {
                        ExistingPost.Votes = ExistingPost.Votes + 1;
                    }
                    else
                    {
                        ExistingPost.Votes = ExistingPost.Votes - 1;
                    }
                    await DbContext.SaveChangesAsync();
                    return ExistingPost.Votes;
                }
            }
            ExistingPost.HandsEmails.Add(userEmail);
            ExistingPost.HandsValues.Add(handRequestDto.UpOrDown);
            if (handRequestDto.UpOrDown == true)
            {
                ExistingPost.Votes = ExistingPost.Votes + 1;
            } else
            {
                ExistingPost.Votes = ExistingPost.Votes - 1;
            }
            await DbContext.SaveChangesAsync();
            return ExistingPost.Votes;
        }
    }
}
