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
        public PostController(IPostRepository postRepository, UserManager<ApplicationUser> userManager)
        {
            this.postRepository = postRepository;
            this.userManager = userManager;
        }

        private async Task<bool> AuthorizePostOwnership(Guid id, string userName)
        {
            var postToUpdate = await postRepository.GetPostByIdAsync(id);
            if (postToUpdate == null)
            {
                return false;
            }
            if (postToUpdate.UserName != userName)
            {
                return false;
            }
            return true;
        }

        [HttpPost]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> CreateAsync([FromBody] AddPostDto addPostDto)
        {
            if (ModelState.IsValid == false)
            {
                return BadRequest(ModelState);
            }
            var postDomainModel = new Post
            {
                Title = addPostDto.Title,
                Body = addPostDto.Body,
                CreatedDate = DateTime.UtcNow,
                UserName = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value,
                ForumId = addPostDto.ForumId,
                HandsValues = [],
                HandsEmails = [],
                Votes = 0
            };
            postDomainModel = await postRepository.CreatePostAsync(postDomainModel);
            return Ok(postDomainModel);
        }
        [HttpGet]
        public async Task<IActionResult> GetPaginatedPostsBy(Guid ForumId , int Page, int PageSize, string Filter)
        {
            GetPostsDto? PaginatedPostModels;
            try
            {
                PaginatedPostModels = await postRepository.GetAllPostsByVotes(ForumId, Page, PageSize, Filter);
            } catch (Exception ex) 
            {
                return NotFound($" Error wrong: {ex.Message}");
            }
            return Ok(PaginatedPostModels);
        }

        [HttpGet]
        [Route("single")]
        public async Task<IActionResult> GetPostById(Guid id)
        {
            Post? PostDomainModel;
            try
            {
                PostDomainModel = await postRepository.GetPostByIdAsync(id);
            } catch (Exception ex)
            {
                return BadRequest($"{ex.Message}");
            }
            return Ok(PostDomainModel);
        }

        [HttpPut]
        [Route("{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> UpdatePostBody([FromRoute] Guid Id, [FromBody] string NewBody)
        {

            string userName = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;
            if (!await AuthorizePostOwnership(Id, userName))
            {
                return BadRequest("No authorization");

            }
            Post? updatetPost;
            try
            {
                updatetPost = await postRepository.EditPostBody(Id, NewBody);
            } catch (Exception ex) 
            {
                return NotFound($"{ex.Message}");
            }
            return Ok(updatetPost);
        }

        [HttpDelete]
        [Route("{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> DeletePost([FromRoute] Guid id)
        {
            string userName = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;
            Post? PostDomainModel;
            if (!await AuthorizePostOwnership(id, userName))
            {
                return BadRequest("No authorization");

            }
            try
            {
                PostDomainModel = await postRepository.DeletePost(id);
            } catch (Exception ex)
            {
                return NotFound($"{ex.Message}");
            }
            return Ok("Post Deleted");
        }

        [HttpPost]
        [Route("vote")]
        [Authorize(AuthenticationSchemes =JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> VoteOnPost([FromBody] HandRequestDto handRequestDto)
        {
            Console.Write(handRequestDto);
            string userEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;
            handRequestDto.UserEmail = userEmail;
            long voteCounter;
            try
            {
                voteCounter = await postRepository.PutHandDownOrUp(handRequestDto);
            } catch (Exception ex)
            {
                return BadRequest($"{ex.Message}");
            }
            return Ok(voteCounter);
        }
    }
}
