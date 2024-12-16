using Agora.Data;
using Agora.Models.Domain;
using Agora.Models.Dto;
using Agora.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;


namespace Agora.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CommentController: Controller
    {
        private readonly ICommentRepository commentRepository;
        private readonly UserManager<ApplicationUser> userManager;
        public CommentController(ICommentRepository commentRepository, UserManager<ApplicationUser> userManager)
        {
            this.commentRepository = commentRepository;
            this.userManager = userManager;
        }
        private async Task<bool> AuthorizePostOwnership(Guid id, string userEmail)
        {
            var postToUpdate = await commentRepository.GetCommentByIdAsync(id);
            if (postToUpdate == null)
            {
                return false;
            }
            if (postToUpdate.UserEmail != userEmail)
            {
                return false;
            }
            return true;
        }

        [HttpPost]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> CreateAsync([FromBody] AddCommentDto addCommentDto)
        {
            if(ModelState.IsValid == false)
            {
                return BadRequest("Bad Model");
            }
            
            var CommentDomainModel = new Comment
            {
                Body = addCommentDto.Body,
                CreatedDate = DateTime.UtcNow,
                UserEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value,
                HandsEmails = [],
                HandsValue = [],
                Votes = 0,
                PostId = addCommentDto.PostId,
            };

            Console.Write("\n Creation START \n");
            CommentDomainModel = await commentRepository.CreateCommentAsync(CommentDomainModel);
            return Ok(CommentDomainModel);
        }
        [HttpGet]
        public async Task<IActionResult> GetPaginatedCommentsBy(Guid id, int Page, int PageSize, string Filter)
        {
            // Do Poprawy
            GetCommentsDto? PaginatedPostModel;
            try
            {
                PaginatedPostModel = await commentRepository.GetAllCommentsFromPostAsync(id, Page, PageSize, Filter);
            }
            catch (Exception ex)
            {
                return BadRequest($"{ex.Message}");
            }
            return Ok(PaginatedPostModel);
        }
        [HttpDelete]
        [Route("{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> DeleteComment([FromRoute] Guid id)
        {
            string userName = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;
            if(!await AuthorizePostOwnership(id, userName))
            {
                return BadRequest("User Not Authorized");
            }
            try
            {
                var commentDomainModel = await commentRepository.DeleteCommentAsync(id);
            }
            catch (Exception ex)
            {
                return BadRequest($"{ex.Message}");
            }
            return Ok("Deleted");
        }


        [HttpPut]
        [Route("{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]

        public async Task<IActionResult> UpdatePostBody([FromRoute] Guid id, [FromBody] string newBody)
        {
            string userName = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Name).Value;
            Comment updateComment;
            if (!await AuthorizePostOwnership(id, userName))
            {
                return BadRequest("No Authorization");
            }
            try
            {
                updateComment = await commentRepository.EditCommentBodyAsync(id, newBody);
            }
            catch (Exception ex)
            {
                return BadRequest($"{ex.Message}");
            }
            return Ok(updateComment);
        }

        [HttpPost]
        [Route("vote")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> VoteOnComment([FromBody] HandRequestDto handRequestDto)
        {
            string userEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;
            handRequestDto.UserEmail = userEmail;
            long voteCounter;
            try
            {
                voteCounter = await commentRepository.PutHandDownOrUp(handRequestDto);
            } catch (Exception ex)
            {
                return BadRequest($"{ex.Message}");
            }
            return Ok(voteCounter);
        }
    }
}
