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
        private readonly ILogger<CommentController> _logger;

        public CommentController(ICommentRepository commentRepository, UserManager<ApplicationUser> userManager, ILogger<CommentController> logger)
        {
            this.commentRepository = commentRepository;
            this.userManager = userManager;
            _logger = logger;
        }

        [HttpPost]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> CreateAsync([FromBody] AddCommentDto addCommentDto)
        {
            if (ModelState.IsValid == false)
            {
                return BadRequest("Bad Model");
            }

            var userEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userEmail))
            {
                return Unauthorized();
            }

            var CommentDomainModel = new Comment
            {
                Body = addCommentDto.Body,
                CreatedDate = DateTime.UtcNow,
                UserEmail = userEmail,
                HandsEmails = [],
                HandsValue = [],
                Votes = 0,
                PostId = addCommentDto.PostId,
            };

            try
            {
                CommentDomainModel = await commentRepository.CreateCommentAsync(CommentDomainModel);
                if (CommentDomainModel == null)
                {
                    _logger.LogError("CreateCommentAsync error");
                    return NotFound("Something went wrong");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in CreateAsync: {ex.Message}");
                return StatusCode(500, "An error occurred while creating the comment.");
            }

            return Ok(CommentDomainModel);
        }

        [HttpGet]
        public async Task<IActionResult> GetPaginatedCommentsBy(Guid id, int Page, int PageSize, string? Filter)
        {
            var UserEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (UserEmail == null)
            {
                UserEmail = "";
            }

            if (id == Guid.Empty)
            {
                _logger.LogWarning("Invalid Post ID in GetPaginatedCommentsBy.");
                return BadRequest("Invalid Post ID.");
            }

            if (Page < 1 || PageSize < 1)
            {
                _logger.LogWarning("Invalid pagination parameters in GetPaginatedCommentsBy.");
                return BadRequest("Page and PageSize must be greater than 0.");
            }

            try
            {
                var PaginatedPostModel = await commentRepository.GetAllCommentsFromPostAsync(id, Page, PageSize, Filter ?? "ByVotesDescending", UserEmail);

                if (PaginatedPostModel == null)
                {
                    _logger.LogWarning($"No comments found for Post ID: {id}");
                    return NoContent();
                }

                return Ok(PaginatedPostModel);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning($"Post ID {id} not found: {ex.Message}");
                return NotFound("Post not found.");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error GetPaginatedCommentsBy: {ex.Message}");
                return StatusCode(500, "An error occurred while retrieving comments.");
            }
        }

        [HttpDelete]
        [Route("{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> DeleteComment([FromRoute] Guid id)
        {
            string? userName = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userName))
            {
                return Unauthorized();
            }
            var postToDelete = await commentRepository.GetCommentByIdAsync(id);
            if (postToDelete == null)
            {
                return NotFound("Comment not found");
            }
            if (postToDelete.UserEmail != userName)
            {
                _logger.LogError($"{postToDelete.Id}");
                return BadRequest("User Not Authorized");
            }
            try
            {
                var commentDomainModel = await commentRepository.DeleteCommentAsync(id);
                if (commentDomainModel == null)
                {
                    return NotFound("Comment not found"); 
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error DeleteComment : {ex.Message}");
                return BadRequest($"{ex.Message}");
            }
            return Ok("Deleted");
        }


        [HttpPut]
        [Route("{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> UpdateCommentBody([FromRoute] Guid id, [FromBody] string newBody)
        {
            string? userName = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userName))
            {
                return Unauthorized();
            }
            Comment updateComment;
            var postToDelete = await commentRepository.GetCommentByIdAsync(id);

            if (postToDelete == null)
            {
                return NotFound("Comment not found");
            }
            if (postToDelete.UserEmail != userName)
            {
                _logger.LogError($"{postToDelete.Id}");
                return BadRequest("User Not Authorized");
            }
            try
            {
                updateComment = await commentRepository.EditCommentBodyAsync(id, newBody);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error UpdatePostBody : {ex.Message}");
                return BadRequest($"{ex.Message}");
            }
            return Ok(updateComment);
        }

        [HttpPost]
        [Route("vote")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> VoteOnComment([FromBody] HandRequestDto handRequestDto)
        {
            string? userEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userEmail))
            {
                return Unauthorized();
            }
            long voteCounter;
            try
            {
                voteCounter = await commentRepository.PutHandDownOrUp(handRequestDto, userEmail);
            } catch (Exception ex)
            {
                _logger.LogError($"Error VoteOnComment : {ex.Message}");

                return BadRequest($"{ex.Message}");
            }
            return Ok(voteCounter);
        }
    }
}
