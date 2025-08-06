using Agora.Data;
using Agora.Models.Domain;
using Agora.Models.Dto;
using Agora.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel;
using System.Security.Claims;

namespace Agora.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ImageController : Controller
    {
        private readonly IImageRepository imageRepository;
        private readonly UserManager<ApplicationUser> userManager;
        private readonly IPostRepository postRepository;
        private readonly ILogger<ImageController> _logger;

        public ImageController(IImageRepository imageRepository, UserManager<ApplicationUser> userManager, IPostRepository postRepository, ILogger<ImageController> logger)
        {
            this.imageRepository = imageRepository;
            this.userManager = userManager;
            this.postRepository = postRepository;
            _logger = logger;
        }

        [HttpPost]
        [Route("UserProfileImage")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> UploadUserImage([FromForm] ImageUploadRequestDto imageUploadRequestDto)
        {
            string UserEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;
            var user = await userManager.FindByEmailAsync(UserEmail);
            if (user == null)
            {
                _logger.LogError("No User found.");
                return BadRequest("No User Found");
            }
            if (user.ImageId != null)
            {
                try
                {
                    await imageRepository.DeleteImage((Guid)user.ImageId);
                } catch (Exception ex)
                {
                    _logger.LogError($"Error UploadUserImage : {ex.Message}");

                    return BadRequest($"{ex.Message}");
                }
            }
            ValidateImageFormat(imageUploadRequestDto);
            if (ModelState.IsValid == false)
            {
                return BadRequest(ModelState);
            }
            var imageDomainModel = new Image
            {
                File = imageUploadRequestDto.File,
                FileExtention = Path.GetExtension(imageUploadRequestDto.File.FileName).Trim(),
                FileSizeInBytes = imageUploadRequestDto.File.Length,
                ImageType = imageUploadRequestDto.ImageType,
                FileName = imageUploadRequestDto.FileName,
                FileDescryption = imageUploadRequestDto.FileDescryption,
                UserEmail = UserEmail,
            };
            var uploadedImage = await imageRepository.Upload(imageDomainModel);
            user.ImageId = uploadedImage.id;
            await userManager.UpdateAsync(user);
            return Ok(imageDomainModel);
        }

        [HttpPost]
        [Route("PostImage")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> UploadUserImage([FromForm] Guid PostId, ImageUploadRequestDto imageUploadRequestDto)
        {
            Post? post;
            string UserEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;


            ValidateImageFormat(imageUploadRequestDto);
            if (ModelState.IsValid == false)
            {
                return BadRequest(ModelState);
            }
            var imageDomainModel = new Image
            {
                File = imageUploadRequestDto.File,
                FileExtention = Path.GetExtension(imageUploadRequestDto.File.FileName).Trim(),
                FileSizeInBytes = imageUploadRequestDto.File.Length,
                ImageType = imageUploadRequestDto.ImageType,
                FileName = imageUploadRequestDto.FileName,
                FileDescryption = imageUploadRequestDto.FileDescryption,
                UserEmail = UserEmail,
            };
            try
            {
                var uploadedImage = await imageRepository.Upload(imageDomainModel);
                post = await postRepository.AddImage(PostId, uploadedImage.id);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error UploadUserImage : {ex.Message}");

                return BadRequest($"{ex.Message}");
            }
            return Ok(post);
        }

        [HttpPost]
        [Route("UploadImage")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> UploadImage([FromForm] ImageUploadRequestDto imageUploadRequestDto)
        {
            string UserEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;
            ValidateImageFormat(imageUploadRequestDto);
            if (ModelState.IsValid == false)
            {
                _logger.LogError("Bad ModelState");
                return BadRequest(ModelState);
            }
            var imageDomainModel = new Image
            {
                File = imageUploadRequestDto.File,
                FileExtention = Path.GetExtension(imageUploadRequestDto.File.FileName).Trim(),
                FileSizeInBytes = imageUploadRequestDto.File.Length,
                ImageType = imageUploadRequestDto.ImageType,
                FileName = imageUploadRequestDto.FileName,
                FileDescryption = imageUploadRequestDto.FileDescryption,
                UserEmail = UserEmail,
            };
            try
            {
                var uploadedImage = await imageRepository.Upload(imageDomainModel);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error UploadImage : {ex.Message}");

                return BadRequest($"{ex.Message}");
            }
            return Ok(imageDomainModel);
        }

        [HttpGet]
        [Route("single")]
        public async Task<IActionResult> GetSingleImage(Guid ImageId)
        {

            ReturnImageDto returnImageDto = new();
            try
            {
                string ImagePath = await imageRepository.ReturnImageRouteAsync(ImageId);
                returnImageDto.ImagePath = ImagePath;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error GetSingleImage : {ex.Message}");

                return BadRequest($"{ex.Message}");
            }
            return Ok(returnImageDto);
        }

        [HttpGet]
        [Route("getUserProfileImages")]
        public async Task<IActionResult> GetProfileImages([FromQuery] List<string> emails)
        {
            if (emails == null || emails.Count == 0)
            {
                _logger.LogError("No email provided");
                return BadRequest("No emails provided.");
            }

            var Emails = emails.ToArray();

            try
            {
                var images = await imageRepository.ReturnImageByEmailAsync(Emails);
                return Ok(images);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error GetProfileImages : {ex.Message}");
                return BadRequest($"{ex.Message}");
            }
        }

        [HttpGet]
        [Route("getImageByCategory/{category}")]
        public async Task<IActionResult> ReturnImagesByCategory([FromRoute] string category)
        {
            List<Image>? images;
            try
            {
                images = await imageRepository.ReturnImagesByCategory(category);
            } catch (Exception ex)
            {
                _logger.LogError($"Error ReturnImagesByCategory : {ex.Message}");

                return BadRequest($"{ex.Message}");
            }
            return Ok(images);
        }

        private void ValidateImageFormat(ImageUploadRequestDto imageUploadRequestDto)
        {
            var allowedExtentions = new string[] { ".jpg", ".jpeg", ".png" };
            if (!allowedExtentions.Contains(Path.GetExtension(imageUploadRequestDto.File.FileName)))
            {
                ModelState.AddModelError("file", "Unsuported file extension");
            }
            if(imageUploadRequestDto.File.Length > 10485760)
            {
                ModelState.AddModelError("file", "File size more than 10MB");
            }
        }
    }
}
