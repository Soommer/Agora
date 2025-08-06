using Agora.Data;
using Agora.Models.Dto;
using Agora.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Agora.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class Auth: ControllerBase
    {
        private readonly UserManager<ApplicationUser> userManager;
        private readonly ITokenRepository tokenRepository;
        private readonly IImageRepository imageRepository;
        private readonly ILogger<Auth> _logger;
        private readonly IConfiguration _configuration;

        public Auth(UserManager<ApplicationUser> userManager, ITokenRepository tokenRepository, IImageRepository imageRepository, ILogger<Auth> logger, IConfiguration configuration)
        {
            this.userManager = userManager;
            this.tokenRepository = tokenRepository;
            this.imageRepository = imageRepository;
            _configuration = configuration;
            _logger = logger;

        }


        private string GenerateJwtToken(ApplicationUser user)
        {
            var authClaims = new[]
            {
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var authSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                expires: DateTime.UtcNow.AddMinutes(15), // JWT ważny 15 min
                claims: authClaims,
                signingCredentials: new SigningCredentials(authSigningKey, SecurityAlgorithms.HmacSha256)
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
        // POST: /api/Auth/Register
        [HttpPost]
        [Route("Register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto registerRequestDto)
        {
            _logger.LogInformation("Register attempt for user: {Email}", registerRequestDto.Email);

            var identityUser = new ApplicationUser
            {
                UserName = registerRequestDto.Username,
                Email = registerRequestDto.Email,
            };

            var registerResult = await userManager.CreateAsync(identityUser, registerRequestDto.Password);
            if (!registerResult.Succeeded)
            {
                _logger.LogError("User creation failed: {Errors}", string.Join("; ", registerResult.Errors.Select(e => e.Description)));
                return BadRequest("User creation failed: " + string.Join("; ", registerResult.Errors.Select(e => e.Description)));
            }

            if (registerRequestDto.Roles != null && registerRequestDto.Roles.Any())
            {
                var rolesResult = await userManager.AddToRolesAsync(identityUser, registerRequestDto.Roles);
                if (!rolesResult.Succeeded)
                {
                    _logger.LogError("Adding roles failed: {Errors}", string.Join("; ", rolesResult.Errors.Select(e => e.Description)));
                    return BadRequest("Adding roles failed: " + string.Join("; ", rolesResult.Errors.Select(e => e.Description)));
                }

                var jwtToken = tokenRepository.CreateJwtToken(identityUser, registerRequestDto.Roles.ToList());
                var response = new LoginResponseDto
                {
                    JwtToken = jwtToken,
                };
                return Ok(response);
            }

            _logger.LogInformation("User registered without roles.");
            return Ok(new LoginResponseDto
            {
                JwtToken = tokenRepository.CreateJwtToken(identityUser, new List<string>())
            });
        }


        // POST: /api/Auth/Login
        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
        {
            var user = await userManager.FindByEmailAsync(request.Email);
            if (user == null || !await userManager.CheckPasswordAsync(user, request.Password))
            {
                return Unauthorized("Invalid email or password.");
            }

            var jwtToken = GenerateJwtToken(user);
            var refreshToken = await tokenRepository.GenerateRefreshTokenAsync(user);

            return Ok(new LoginResponseDto
            {
                JwtToken = jwtToken,
                RefreshToken = refreshToken,
            });
        }
        [HttpPost("RefreshToken")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto request)
        {
            var user = await tokenRepository.ValidateRefreshTokenAsync(request.RefreshToken);
            if (user == null)
            {
                return Unauthorized("Invalid or expired refresh token."); 
            }

            var newJwtToken = GenerateJwtToken(user);

            var newRefreshToken = await tokenRepository.GenerateRefreshTokenAsync(user);

            return Ok(new RefreshTokenResponseDto
            {
                JwtToken = newJwtToken,
                RefreshToken = newRefreshToken
            });
        }
        [HttpGet]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> GetUserInfo()
        {
            var userEmail = HttpContext.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;

            if (string.IsNullOrEmpty(userEmail))
            {
                _logger.LogError("Missing email claim");
                return Unauthorized("Missing email claim");
            }
            if (string.IsNullOrEmpty(userEmail))
            {
                _logger.LogError("Email claim not found");
                return Unauthorized("Unauthorized");
            }

            var user = await userManager.FindByEmailAsync(userEmail);
            if (user == null)
            {
                _logger.LogError("User not found");
                return BadRequest("No User");
            }

            var userDto = new UserInfoDto
            {
                Name = user.UserName,
                Email = user.Email,
                Image = ""
            };

            if (user.ImageId != null)
            {
                var image = await imageRepository.GetImageAsync(user.ImageId.Value);
                if (image != null)
                {
                    userDto.Image = image.FilePath;
                }
            }

            return Ok(userDto);
        }


        [HttpPut]
        [Route("EmailChange")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> ChangeUserEmail([FromBody] LoginRequestDto loginRequestDto)
        {

            var userEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;

            var user = await userManager.FindByEmailAsync(userEmail);
            if (user == null) 
            {
                _logger.LogError("No User");

                return BadRequest("No User");
            }
            if (user != null)
            {
                var checkPasswordResoult = await userManager.CheckPasswordAsync(user, loginRequestDto.Password);

                if (checkPasswordResoult)
                {
                    var token = await userManager.GenerateChangeEmailTokenAsync(user , loginRequestDto.Email);

                    var resoults = await userManager.ChangeEmailAsync(user, loginRequestDto.Email, token);
                    
                    if( !resoults.Succeeded)
                    {
                        _logger.LogError("Error updating email");

                        return BadRequest("Error updating email");
                    }

                    user.Email = loginRequestDto.Email;
                    var roles = await userManager.GetRolesAsync(user);

                    var jwtToken = tokenRepository.CreateJwtToken(user, roles.ToList());

                    var response = new LoginResponseDto
                    {
                        JwtToken = jwtToken,
                    };
                    return Ok(response);
                }
            }
            _logger.LogError("Incorect Password or Email");

            return BadRequest("Incorect Password or Email");
        }

        [HttpPut]
        [Route("PasswordChange")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> ChangePassword([FromBody] PasswordChangeDTO passwordChangeDTO)
        {
            var userEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;
            var user = await userManager.FindByEmailAsync(userEmail);
            if (user != null)
            {
                var checkPasswordResoult = await userManager.CheckPasswordAsync(user, passwordChangeDTO.oldPassword);

                if (checkPasswordResoult)
                {

                    var resoults = await userManager.ChangePasswordAsync(user,passwordChangeDTO.oldPassword, passwordChangeDTO.newPassword);

                    if (!resoults.Succeeded)
                    {

                        _logger.LogError("Error updating password");
                        return BadRequest("Error updating password");
                    }

                    return Ok("Password Changed");
                }
            }
            _logger.LogError("Incorect Password");

            return BadRequest("Incorect Password");
        }
    }
}
