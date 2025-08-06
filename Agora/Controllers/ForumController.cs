using Agora.Models.Domain;
using Agora.Models.Dto;
using Agora.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Agora.Data;



namespace Agora.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ForumController: Controller
    {
        private readonly IForumRepository forumRepository;
        private readonly UserManager<ApplicationUser> userManager;
        private readonly ILogger<ForumController> _logger;
        public ForumController(IForumRepository forumRepository,UserManager<ApplicationUser> userManager, ILogger<ForumController> logger)
        {
            this.forumRepository = forumRepository;
            this.userManager = userManager;
            _logger = logger;
        }


        [HttpGet]
        public async Task<IActionResult> GetAllForums()
        {
            try
            {
                var forums = await forumRepository.GetAllForums();
                if (forums == null)
                {
                    return NoContent();
                }
                return Ok(forums);
            }
            catch (Exception ex) 
            { 
                _logger.LogError($"Error GetAllForums : {ex.Message}");
                return BadRequest($"{ex.Message}");
            }
        }

        [HttpGet]
        [Route("getUserForums")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> GetUsersForums()
        {
            var userEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;
            try
            {
                ApplicationUser? user = await userManager.FindByEmailAsync(userEmail);
                if (user == null)
                {
                    _logger.LogWarning("No User GetUSersForums");
                    return NoContent();
                }
                var usersForums = await forumRepository.ReturnUserForums(user.LikedAgoras.ToArray());
                return Ok(usersForums);
            }
            catch (Exception ex) 
            {
                _logger.LogError($"Error retrieving users forum: {ex.Message}");
                return BadRequest($"{ex.Message}");
            }
        }

        [HttpGet]
        [Route("Search")]
        public async Task<IActionResult> GetSearchResoults([FromQuery] string searchQuery)
        {
            List<GetSearchResoultsDto>? result;
            if (string.IsNullOrWhiteSpace(searchQuery))
            {
                _logger.LogError("Search query connot be empty");
                return BadRequest("Search query cannot be empty.");
            };
            try
            {
                result = await forumRepository.ReturnSearchResoults(searchQuery);
            } 
            catch (Exception ex)
            {
                _logger.LogError($"GetSearchResoults error: {ex.Message}");
                return BadRequest($"Error: {ex.Message}");
            }
            if (result.Count == 0)
            {
                _logger.LogError("No Content");
                return NoContent();
            }
            return Ok(result);
        }
        [HttpGet]
        [Route("GetById")]
        public async Task<IActionResult> GetForumById(Guid id)
        {
            GetForumDto? ForumDomainModel;

            string? userEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;

            try
            {
                ForumDomainModel = await forumRepository.GetById(id, userEmail ?? "-");

                if (ForumDomainModel == null)
                {
                    _logger.LogWarning($"Forum o ID {id} nie znalezione.");
                    return NotFound("Forum not found." );
                }
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning($"Forum o ID {id} nie znalezione. {ex.Message}");
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Błąd pobierania forum {id}: {ex.Message}");
                return BadRequest($"Error: {ex.Message}");
            }

            return Ok(ForumDomainModel);
        }

        [HttpPost]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> CreateNewForum([FromBody] AddForumDto addForumDto)
        {
            if (addForumDto == null || string.IsNullOrWhiteSpace(addForumDto.Name) || string.IsNullOrWhiteSpace(addForumDto.Description))
            {
                _logger.LogWarning("Invalid forum data received.");
                return BadRequest("Forum name and description are required.");
            }
            var userEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userEmail))
            {
                _logger.LogWarning("Unauthorized user attempted to create a forum.");
                return Unauthorized("User not authenticated.");
            }
            var forumDomainModel = new Forum
            {
                Name = addForumDto.Name,
                Description = addForumDto.Description,
                Users = 0,
                CreatedAt = DateTime.UtcNow,
                CreatedByUserId = userEmail,
                BannerUrl = "to add",
                MiniatureUrl = "to add",
            };
            try
            {
                forumDomainModel = await forumRepository.CreateForum(forumDomainModel);
                return Ok(forumDomainModel);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning($"Forum creation failed: {ex.Message}");
                return NotFound("User not found.");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error while creating new forum {ex.Message}");
                return BadRequest($"{ex.Message}");
            }
        }



        [HttpGet]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [Route("ping")]
        public async Task<IActionResult> Ping()
        {
            var userEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value.Trim();
            return Ok(userEmail);
        }

        [HttpGet]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [Route("userInForum/{id:Guid}")]
        public async Task<IActionResult> IsInForum([FromRoute] Guid id)
        {
            var userName = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value?.Trim();

            if (string.IsNullOrEmpty(userName))
            {
                return BadRequest("No User Name");
            }

            try
            {
                bool isInForum = await forumRepository.CheckIfUserInForum(id, userName);
                return Ok(isInForum);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Forum {id} not found: {ex.Message}");
                return BadRequest(ex.Message);
            }
        }

        [HttpDelete]
        [Route("{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> DeleteForum([FromRoute] Guid id)
        {
            var userEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userEmail))
            {
                _logger.LogWarning("Unauthorized user attempted to delete a forum.");
                return Unauthorized("User not authenticated.");
            }
            var forumDomain = await forumRepository.GetById(id, "none");
            if (forumDomain == null)
            {
                _logger.LogWarning($"Forum with ID {id} not found.");
                return NotFound("Forum not found.");
            }

            if (userEmail != forumDomain.CreatedByUserId)
            {
                _logger.LogWarning($"User {userEmail} is not the owner of forum {id}.");
                return Forbid(); 
            }
            try
            {
                var deletedForum = await forumRepository.DeleteForum(id);
                return Ok(deletedForum);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error deleting forum {id}: {ex.Message}");
                return StatusCode(500, "An error occurred while deleting the forum.");
            }
        }


        [HttpPut]
        [Route("join/{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> AddUserToForum([FromRoute] Guid id)
        {

            var userEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userEmail))
            {
                _logger.LogWarning("Unauthorized user attempted to join a forum.");
                return Unauthorized("User not authenticated."); 
            }

            string? userName;
            try
            {
                userName = await forumRepository.AddUserToForum(id, userEmail);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning($"Forum with ID {id} not found. {ex.Message}");
                return NotFound("Forum not found."); 
            }
            catch (Exception ex)
            {
                _logger.LogError($"AddUserToForum failed: {id}: {ex.Message}");
                return StatusCode(500, "An error occurred while adding the user to the forum."); 
            }
            var user = await userManager.FindByEmailAsync(userEmail);
            if (user == null)
            {
                _logger.LogError($"User {userEmail} not found.");
                return NotFound("User not found."); 
            }

            user.LikedAgoras ??= new List<Guid>();

            if (!user.LikedAgoras.Contains(id))
            {
                user.LikedAgoras.Add(id);
                await userManager.UpdateAsync(user);
            }

            return Ok(userName);
        }


        [HttpPut]
        [Route("banner/{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> AddBannerToForum([FromQuery] string bannerUrl, [FromRoute] Guid id)
        {
            if (string.IsNullOrWhiteSpace(bannerUrl))
            {
                _logger.LogWarning("Banner URL cannot be empty.");
                return BadRequest("Banner URL is required.");
            }

            var userEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userEmail))
            {
                _logger.LogWarning("Unauthorized user attempted to change forum banner.");
                return Unauthorized("User not authenticated."); 
            }

            try
            {
                var forum = await forumRepository.GetById(id, userEmail);
                if (forum == null)
                {
                    _logger.LogWarning($"Forum with ID {id} not found.");
                    return NotFound("Forum not found."); 
                }
                if (forum.CreatedByUserId != userEmail)
                {
                    _logger.LogWarning($"User {userEmail} is not the owner of forum {id}.");
                    return Forbid(); 
                }
                string banner = await forumRepository.AddBannerToForum(id, bannerUrl);
                return Ok(banner);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning($"Forum with ID {id} not found. {ex.Message}");
                return NotFound("Forum not found."); 
            }
            catch (Exception ex)
            {
                _logger.LogError($"AddBannerToForum failed: {ex.Message}");
                return StatusCode(500, "An error occurred while updating the banner."); 
            }
        }

        [HttpPut]
        [Route("minature/{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> AddMinatureToForum([FromQuery] string miniatureUrl, [FromRoute] Guid id)
        {
            if (string.IsNullOrWhiteSpace(miniatureUrl))
            {
                _logger.LogWarning("Miniature URL cannot be empty.");
                return BadRequest("Miniature URL is required.");
            }

            var userEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userEmail))
            {
                _logger.LogWarning("Unauthorized user attempted to change forum miniature.");
                return Unauthorized("User not authenticated."); 
            }

            try
            {
                var forum = await forumRepository.GetById(id, userEmail);
                if (forum == null)
                {
                    _logger.LogWarning($"Forum with ID {id} not found.");
                    return NotFound("Forum not found."); 
                }
                if (forum.CreatedByUserId != userEmail)
                {
                    _logger.LogWarning($"User {userEmail} is not the owner of forum {id}.");
                    return Forbid(); 
                }

                string miniature = await forumRepository.AddMiniatureToForum(id, miniatureUrl);
                return Ok(miniature);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning($"Forum with ID {id} not found. {ex.Message}");
                return NotFound("Forum not found."); 
            }
            catch (Exception ex)
            {
                _logger.LogError($"AddMinatureToForum failed: {ex.Message}");
                return StatusCode(500, "An error occurred while updating the miniature."); 
            }
        }


        [HttpPut]
        [Route("remove/{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> RemoveUserFromForum([FromRoute] Guid id)
        {
            var userEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userEmail))
            {
                _logger.LogWarning("Unauthorized user attempted to leave forum.");
                return Unauthorized("User not authenticated."); 
            }

            try
            {
                var forum = await forumRepository.GetById(id, userEmail);
                if (forum == null)
                {
                    _logger.LogWarning($"Forum with ID {id} not found.");
                    return NotFound("Forum not found.");
                }

                if (forum.CreatedByUserId == userEmail)
                {
                    _logger.LogWarning($"Owner {userEmail} attempted to leave their own forum {id}.");
                    return Forbid();
                }
                var isInForum = await forumRepository.CheckIfUserInForum(id, userEmail);
                if (!isInForum)
                {
                    _logger.LogWarning($"User {userEmail} is not a member of forum {id}.");
                    return BadRequest("User is not a member of this forum."); 
                }
                string userName = await forumRepository.RemoveUserFromForum(id, userEmail);

                var user = await userManager.FindByEmailAsync(userEmail);
                if (user == null)
                {
                    _logger.LogError("User not found in database.");
                    return NotFound("User not found."); 
                }
                user.LikedAgoras.Remove(id);
                await userManager.UpdateAsync(user);

                return Ok(userName);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning($"Forum with ID {id} not found. {ex.Message}");
                return NotFound("Forum not found.");
            }
            catch (Exception ex)
            {
                _logger.LogError($"RemoveUserFromForum failed: {ex.Message}");
                return StatusCode(500, "An error occurred while removing the user from the forum.");
            }
        }
    }
}
