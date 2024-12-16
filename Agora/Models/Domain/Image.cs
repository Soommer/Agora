using System.ComponentModel.DataAnnotations.Schema;

namespace Agora.Models.Domain
{
    public class Image
    {
        public Guid id { get; set; }

        [NotMapped]
        public IFormFile File { get; set; }
        public string UserEmail {  get; set; }
        public string FileName { get; set; }
        public string? FileDescryption {  get; set; }
        public string FileExtention { get; set; }
        public string ImageType { get; set; }
        public long FileSizeInBytes { get; set; }
        public string FilePath { get; set; }
    }
}
