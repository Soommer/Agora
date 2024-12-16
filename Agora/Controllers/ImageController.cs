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
    public class ImageController : Controller
    {
        private readonly IImageRepository imageRepository;
        private readonly UserManager<ApplicationUser> userManager;
        public ImageController(IImageRepository imageRepository, UserManager<ApplicationUser> userManager) 
        {
            this.imageRepository = imageRepository;
            this.userManager = userManager;
        }

        [HttpPost]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> UploadUserImage([FromForm] ImageUploadRequestDto imageUploadRequestDto)
        {
            string UserEmail = HttpContext.User.Claims.Single(x => x.Type == ClaimTypes.Email).Value;
            var user = await userManager.FindByNameAsync(UserEmail);
            if (user == null)
            {
                return BadRequest("No User Found");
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
