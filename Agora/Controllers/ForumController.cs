using Agora.Models.Domain;
using Agora.Models.Dto;
using Agora.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Agora.Data;
using Microsoft.AspNetCore.Http.HttpResults;


namespace Agora.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ForumController: Controller
    {
        private readonly IForumRepository forumRepository;
        private readonly UserManager<ApplicationUser> userManager;
        public ForumController(IForumRepository forumRepository,UserManager<ApplicationUser> userManager)
        {
            this.forumRepository = forumRepository;
            this.userManager = userManager;
        }


        [HttpGet]
        //[Authorize]
        public async Task<IActionResult> GetAllForums()
        {
            var forums = await forumRepository.GetAllForums();
            return Ok(forums);
        }

        [HttpGet]
        [Route("GetById")]

        //[Authorize]
        public async Task<IActionResult> GetForumById(Guid id , string userEmail) 
        {
            userEmail = userEmail.Trim();
            bool isInForum = await forumRepository.CheckIfUserInForum(id, userEmail);
            GetForumDto? ForumDomainModel;
            try
            {
                ForumDomainModel = await forumRepository.GetById(id, userEmail);
            }
            catch (Exception ex)
            {
                return BadRequest($"{ex.Message}");
            }
            return Ok(ForumDomainModel);
        }

        [HttpPost]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> CreateNewForum([FromBody] AddForumDto addForumDto)
        {
            var forumDomainModel = new Forum
            {
                Name = addForumDto.Name,
                Description = addForumDto.Description,
                Users = 0,
                BanerUrl = addForumDto.BanerUrl,
                MiniatureUrl = addForumDto.MiniatureUrl,
                CreatedAt = DateTime.UtcNow,
                CreatedByUserId = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value
            };

            forumDomainModel = await forumRepository.CreateForum(forumDomainModel);
            return Ok(forumDomainModel);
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
            var userName = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value.Trim();
            if (userName != null) {
                try
                {
                    bool isInForum = await forumRepository.CheckIfUserInForum(id, userName);
                    if (isInForum)
                    {
                        return Ok(true);
                    }
                    else
                    {
                        return Ok(false);
                    }
                } catch (Exception ex) {
                    return BadRequest(ex.Message);
                }
            }
            return BadRequest("No User Name");
        }

        [HttpDelete]
        [Route("{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]

        public async Task<IActionResult> DeleteForum([FromRoute] Guid id)
        {
            var ForumDomain = await forumRepository.GetById(id, "none");
            Forum? deletedForum;
            if (ForumDomain == null) 
            {
                return BadRequest("Not Found");
            }
            var userEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;
            if(userEmail != ForumDomain.CreatedByUserId)
            {
                return BadRequest("Not Owner");
            }
            try
            {
                deletedForum = await forumRepository.DeleteForum(id);
            } catch (Exception ex)
            {
                return BadRequest($"{ex.Message}");
            }
            return Ok(deletedForum);
        }

        [HttpPut]
        [Route("join/{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> AddUserToForum([FromRoute] Guid id)
        {
            var userEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;
            string? userName;
            try
            {
               userName = await forumRepository.AddUserToForum(id, userEmail);
            } catch (Exception ex)
            {
                return BadRequest($"{ex.Message}");
            }
            var user = await userManager.FindByEmailAsync(userEmail);
            if(user == null)
            {
                return NotFound("No User");
            }
            user.LikedAgoras.Add(id);
            await userManager.UpdateAsync(user);
            return Ok(userName);
        }

        [HttpPut]
        [Route("remove/{id:Guid}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> RemoveUserFromForum([FromRoute] Guid id)
        {
            var userEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;
            string? userName;
            try
            {
                userName = await forumRepository.RemoveUserFromForum(id, userEmail);
            } catch (Exception ex)
            {
                return BadRequest($"{ex.Message}");
            }
            var user = await userManager.FindByEmailAsync(userEmail);
            if (user == null)
            {
                return NotFound("No User");
            }
            user.LikedAgoras.Remove(id);
            await userManager.UpdateAsync(user);
            return Ok(userName);
        }

    }
}
