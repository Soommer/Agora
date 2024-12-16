using System.ComponentModel.DataAnnotations;

namespace Agora.Models.Dto
{
    public class ImageUploadRequestDto
    {
        [Required]
        public IFormFile File { get; set; }
        [Required]
        public string FileName { get; set; }
        [Required]
        public string ImageType { get; set; }

        public string? FileDescryption {  get; set; }
    }
}
