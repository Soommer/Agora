using Agora.Models.Domain;

namespace Agora.Repositories
{
    public interface IImageRepository
    {
        Task<Image> Upload(Image image);
        Task<Image?> GetImageAsync(Guid id);
        Task<Image?> DeleteImage(Guid ImageId);
        Task<string> ReturnImageRouteAsync(Guid ImageId);
        Task<string[]> ReturnImageByEmailAsync (string[] Emails);
        Task<List<Image>> ReturnImagesByCategory(string Category);
    }
}
