using Agora.Models.Domain;

namespace Agora.Repositories
{
    public interface IImageRepository
    {
        Task<Image> Upload(Image image);
    }
}
