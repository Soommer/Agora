using Agora.Data;
using Agora.Models.Domain;
using Agora.Models.Dto;
using Microsoft.EntityFrameworkCore;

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

        public async Task<GetPostsDto> GetAllPostsByVotes(Guid forumId, int Page, int PageSize, string Filter)
        {
            Guid propGuid = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6");
            int skipNumber;
            if (Page == 1)
            {
                skipNumber = 0;
            }
            else
            {
                skipNumber = (Page - 1) * PageSize;
                Console.WriteLine($"{skipNumber}");
            }
            int postCount = await DbContext.Posts.CountAsync();
            if(skipNumber > postCount)
            {
                skipNumber = postCount;
            }
            Console.WriteLine($"{skipNumber} ,{PageSize}, {Page}, Total Posts {postCount}");
            List<Post>? posts;
            List<PostReturn> postsToReturn = new List<PostReturn>();
            switch (Filter)
            {
                case "ByVotesAscending":
                    if (forumId == propGuid)
                    {
                        posts = await DbContext.Posts.OrderByDescending(s => s.Votes).Skip(skipNumber).Take(PageSize).ToListAsync();
                    }
                    else
                    {
                        posts = await DbContext.Posts.OrderByDescending(s => s.Votes).Where(i => i.ForumId == forumId).Skip(skipNumber).Take(PageSize).ToListAsync();
                    }
                    foreach (Post post in posts)
                    {
                        Forum? forum = await DbContext.Forums.FirstOrDefaultAsync(x => x.Id == post.ForumId);
                        post.Forum = forum;

                        postsToReturn.Add(new PostReturn { 
                            Id = post.Id,
                            Title = post.Title,
                            Body = post.Body,
                            CreatedDate = post.CreatedDate,
                            UserName = post.UserName,
                            HandsEmails = post.HandsEmails,
                            HandsValues = post.HandsValues,
                            Votes = post.Votes,
                            ForumId = post.ForumId,
                            ForumName = post.Forum.Name});
                    }
                    posts.Reverse();
                    break;
                case "ByVotesDescending":
                    posts = await DbContext.Posts.OrderByDescending(s => s.Votes).Skip(skipNumber).Take(PageSize).ToListAsync();
                    foreach (Post post in posts)
                    {
                        Forum? forum = await DbContext.Forums.FirstOrDefaultAsync(x => x.Id == post.ForumId);
                        post.Forum = forum;

                        postsToReturn.Add(new PostReturn
                        {
                            Id = post.Id,
                            Title = post.Title,
                            Body = post.Body,
                            CreatedDate = post.CreatedDate,
                            UserName = post.UserName,
                            HandsEmails = post.HandsEmails,
                            HandsValues = post.HandsValues,
                            Votes = post.Votes,
                            ForumId = post.ForumId,
                            ForumName = post.Forum.Name
                        });
                    }
                    break;
                default:
                    posts = null;
                    break;
            }

            return new GetPostsDto
            {
                Posts = postsToReturn,
                PageNumber = Page,
                PageSize = PageSize
            };
        }

        public async Task<Post> GetPostByIdAsync(Guid Id)
        {
            var ExistingPost = await DbContext.Posts.FirstOrDefaultAsync(x => x.Id == Id);
            if (ExistingPost == null)
            {
                throw new Exception("No Post");
            }
            return ExistingPost;
        }

        public async Task<long> PutHandDownOrUp(HandRequestDto handRequestDto)
        {
            Post? ExistingPost = await DbContext.Posts.FirstOrDefaultAsync(x => x.Id == handRequestDto.PostId);
            if (ExistingPost == null)
            {
                throw new Exception("Post not Found");
            }
            int index = ExistingPost.HandsEmails.IndexOf(handRequestDto.UserEmail);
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
            ExistingPost.HandsEmails.Add(handRequestDto.UserEmail);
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
