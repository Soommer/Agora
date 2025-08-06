using Agora.Data;
using Agora.Models.Domain;
using Microsoft.EntityFrameworkCore;
using Azure.Storage.Blobs;


namespace Agora.Repositories
{
    public class ImageRepository : IImageRepository
    {
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IHttpContextAccessor httpContextAccessor;
        private readonly ApiDbContext DbContext;
        private readonly BlobServiceClient _blobServiceClient;


        public ImageRepository(IWebHostEnvironment webHostEnvironment, IHttpContextAccessor httpContextAccessor,ApiDbContext dbContext, BlobServiceClient blobServiceClient )
        {
            this.webHostEnvironment = webHostEnvironment;
            this.httpContextAccessor = httpContextAccessor;
            this.DbContext = dbContext;
            this._blobServiceClient = blobServiceClient;    
        }

        public async Task<Image?> DeleteImage(Guid ImageId)
        {
            var ExistingImage = await DbContext.Images.FirstOrDefaultAsync(x => x.id == ImageId);
            if (ExistingImage == null) 
            {
                return null;
            }
            DbContext.Images.Remove(ExistingImage);
            await DbContext.SaveChangesAsync();
            return ExistingImage;
        }

        public async Task<Image?> GetImageAsync(Guid id)
        {
            var Image = await DbContext.Images.FirstOrDefaultAsync(x => x.id == id);
            if (Image == null) 
            {
                return null;
            }
            return Image;
        }

        public async Task<string[]> ReturnImageByEmailAsync(string[] Emails)
        {
            List<string> Images = new List<string>();
            foreach (var Email in Emails)
            {
                var profileImage = await DbContext.Images.Where(i => i.UserEmail == Email && i.FileName == "userprofile").FirstOrDefaultAsync();
                if (profileImage != null)
                {
                    Images.Add(profileImage.FilePath);
                }
                else { 
                    Images.Add("null");
                }
            }
            return Images.ToArray();
        }

        public async Task<string> ReturnImageRouteAsync(Guid ImageId)
        {
            var ExistingImage = await DbContext.Images.FirstOrDefaultAsync(x => x.id == ImageId);
            if (ExistingImage == null) 
            {
                throw new Exception("No Image");
            }
            return ExistingImage.FilePath;
        }

        public async Task<List<Image>> ReturnImagesByCategory(string Category)
        {
            var Images = await DbContext.Images.Where(p => p.FileDescryption == Category).ToListAsync();
            if (Images == null)
            {
                throw new Exception("No Images");
            }
            return Images;
        }

        public async Task<Image> Upload(Image image)
        {

            //validate image
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(image.File.FileName).ToLower();

            if (!allowedExtensions.Contains(extension))
                throw new InvalidOperationException("Nieobsługiwany format pliku.");

            if (image.File.Length > 5 * 1024 * 1024)
                throw new InvalidOperationException("Plik jest zbyt duży.");


            string randomGuid = Guid.NewGuid().ToString();

            var fileName = $"{randomGuid}{extension}";

            var blobClient = _blobServiceClient
                .GetBlobContainerClient("images")
                .GetBlobClient(fileName);

            await using var stream = image.File.OpenReadStream();

            await blobClient.UploadAsync(stream, overwrite: true);

            var blobUrl = blobClient.Uri.ToString();

            var urlFilePath = blobUrl;
            image.FilePath = urlFilePath;

            //Add to image table

            await DbContext.Images.AddAsync(image);
            await DbContext.SaveChangesAsync();

            return image;
        }
    }


}
