using Agora.Data;
using Agora.Models.Dto;
using Agora.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Security.Claims;

namespace Agora.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class Auth: ControllerBase
    {
        private readonly UserManager<ApplicationUser> userManager;
        private readonly ITokenRepository tokenRepository;

        public Auth(UserManager<ApplicationUser> userManager, ITokenRepository tokenRepository)
        {
            this.userManager = userManager;
            this.tokenRepository = tokenRepository;
        }

        // POST: /api/Auth/Register
        [HttpPost]
        [Route("Register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto registerRequestDto)
        {
            var identityUser = new ApplicationUser
            {
                UserName = registerRequestDto.Username,
                Email = registerRequestDto.Email,
            };
            var registerResoult =  await userManager.CreateAsync(identityUser, registerRequestDto.Password);
            if (registerResoult.Succeeded)
            {
                if(registerRequestDto.Roles != null && registerRequestDto.Roles.Any()) 
                {
                    registerResoult = await userManager.AddToRolesAsync(identityUser, registerRequestDto.Roles);
                    if(registerResoult.Succeeded)
                    {
                        var jwtToken = tokenRepository.CreateJwtToken(identityUser, registerRequestDto.Roles.ToList());
                        var response = new LoginResponseDto
                        {
                            JwtToken = jwtToken,
                        };
                        return Ok(response);
                    }
                }
            }
            return BadRequest("Something Wrong");
        }
        // POST: /api/Auth/Login
        [HttpPost]
        [Route("Login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto loginRequestDto)
        {
            var user = await userManager.FindByEmailAsync(loginRequestDto.Email);
            Console.WriteLine("\n USER FOUND \n");
            if(user != null)
            {
                var checkPasswordResoult = await userManager.CheckPasswordAsync(user, loginRequestDto.Password);

                if (checkPasswordResoult)
                {
                    var roles = await userManager.GetRolesAsync(user);

                    //Create Token

                    var jwtToken = tokenRepository.CreateJwtToken(user, roles.ToList());

                    var response = new LoginResponseDto
                    {
                        JwtToken = jwtToken,
                        Useremail = user.Email,
                    };

                    return Ok(response);
                }
            }
            return BadRequest("Incorect Password or Email");
        }
        [HttpGet]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> GetUserInfo()
        {
            var userEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;
            var user = await userManager.FindByEmailAsync(userEmail);
            if (user == null)
            {
                return BadRequest("No User");
            }
            var UserDto = new UserInfoDto
            {
                Name = user.UserName,
                Email = user.Email,
                Image = user.ImageId.ToString(),
            }; 
            return Ok(UserDto);
        }

        [HttpPut]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> ChangeUserEmail([FromBody] LoginRequestDto loginRequestDto)
        {

            var userEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;

            var user = await userManager.FindByEmailAsync(userEmail);
            Console.WriteLine("\n USER FOUND \n");
            if (user != null)
            {


                var checkPasswordResoult = await userManager.CheckPasswordAsync(user, loginRequestDto.Password);

                if (checkPasswordResoult)
                {
                    var token = await userManager.GenerateChangeEmailTokenAsync(user , loginRequestDto.Email);

                    var resoults = await userManager.ChangeEmailAsync(user, loginRequestDto.Email, token);
                    
                    if( !resoults.Succeeded)
                    {
                        return BadRequest("Error updating email");
                    }

                    user.Email = loginRequestDto.Email;
                    var roles = await userManager.GetRolesAsync(user);

                    var jwtToken = tokenRepository.CreateJwtToken(user, roles.ToList());

                    var response = new LoginResponseDto
                    {
                        JwtToken = jwtToken,
                        Useremail = user.Email,
                    };
                    return Ok(response);
                }
            }
            return BadRequest("Incorect Password or Email");
        }

    }
}
