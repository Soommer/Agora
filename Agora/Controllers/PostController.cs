using Agora.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Agora.Models.Dto;
using Agora.Models.Domain;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Agora.Data;



namespace Agora.Controllers
{

    [Route("api/[controller]")]
    [ApiController]
    public class PostController : Controller
    {
        private readonly IPostRepository postRepository;
        private readonly UserManager<ApplicationUser> userManager;
        private readonly IImageRepository imageRepository;
        private readonly ILogger<PostController> _logger;
        public PostController(IPostRepository postRepository, UserManager<ApplicationUser> userManager, IImageRepository imageRepository, ILogger<PostController> logger)
        {
            this.postRepository = postRepository;
            this.userManager = userManager;
            this.imageRepository = imageRepository;
            _logger = logger;
        }


        [HttpPost]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> CreateAsync([FromBody] AddPostDto addPostDto)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogError("Bad ModelState CreateAsync");
                return BadRequest(ModelState);
            }

            var userEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userEmail))
            {
                _logger.LogWarning("Unauthorized attempt to create a post.");
                return Unauthorized();
            }

            var postDomainModel = new Post
            {
                Title = addPostDto.Title,
                Body = addPostDto.Body,
                CreatedDate = DateTime.UtcNow,
                UserName = userEmail,
                ForumId = addPostDto.ForumId,
                HandsValues = [],
                HandsEmails = [],
                Votes = 0
            };

            try
            {
                postDomainModel = await postRepository.CreatePostAsync(postDomainModel);
                return Ok(postDomainModel);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error CreateAsync : {ex.Message}");
                return NotFound($"{ex.Message}");
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetPaginatedPostsBy(Guid ForumId, int Page, int PageSize, string Filter)
        {
            var UserEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (UserEmail == null)
            {
                UserEmail = "";
            }
            try
            {
                GetPostsDto paginatedPosts = await postRepository.GetAllPostsByVotes(ForumId, Page, PageSize, Filter, UserEmail);
                if (paginatedPosts == null || paginatedPosts.Posts.Count == 0)
                {
                    return NoContent();
                }

                var emailList = paginatedPosts.Posts.Select(post => post.UserName).ToArray();
                var userImages = await imageRepository.ReturnImageByEmailAsync(emailList);

                paginatedPosts.Posts.Zip(userImages, (post, image) => post.UserImage = image).ToList();

                return Ok(paginatedPosts);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error GetPaginatedPostsBy : {ex.Message}");

                return BadRequest($"Error occurred: {ex.Message}");
            }
        }

        [HttpGet]
        [Route("single")]
        public async Task<IActionResult> GetPostById(Guid id)
        {
            var UserEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (UserEmail == null)
            {
                UserEmail = "";
            }
            PostReturn? PostDomainModel;
            try
            {
                PostDomainModel = await postRepository.GetPostByIdAsync(id, UserEmail);
            } catch (Exception ex)
            {
                _logger.LogError($"Error GetPostById : {ex.Message}");

                return BadRequest($"{ex.Message}");
            }
            return Ok(PostDomainModel);
        }

        [HttpPut]
        [Route("{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> UpdatePostBody([FromRoute] Guid id, [FromBody] string NewBody)
        {
            string? userName = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userName))
            {
                return Unauthorized();
            }
            try
            {
                var updatetPost = await postRepository.EditPostBody(id, NewBody);
                if (updatetPost == null)
                {
                    return NotFound("Post not found.");
                }

                return Ok(updatetPost);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error UpdatePostBody : {ex.Message}");
                return BadRequest($"An error occurred while updating the post: {ex.Message}");
            }
        }


        [HttpDelete]
        [Route("{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> DeletePost([FromRoute] Guid id)
        {
            Post? PostDomainModel;
            string? userName = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userName))
            {
                return Unauthorized();
            }
            try
            {
                PostDomainModel = await postRepository.DeletePost(id);
            } catch (Exception ex)
            {
                _logger.LogError($"Error DeletePost : {ex.Message}");

                return NotFound($"{ex.Message}");
            }
            return Ok("Post Deleted");
        }

        [HttpPost]
        [Route("vote")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> VoteOnPost([FromBody] HandRequestDto handRequestDto)
        {
            var userEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userEmail))
            {
                return Unauthorized();
            }

            try
            {
                long voteCounter = await postRepository.PutHandDownOrUp(handRequestDto, userEmail);
                return Ok(voteCounter);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error VoteOnPost : {ex.Message}");
                return BadRequest($"{ex.Message}");
            }
        }

    }
}
