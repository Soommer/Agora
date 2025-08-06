using Agora.Models.Domain;

namespace Agora.Models.Dto
{
    public class GetForumDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int Users { get; set; }
        public string BannerUrl { get; set; }
        public string MiniatureUrl{ get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedByUserId { get; set; }
        public bool IsInForum { get; set; }
    }
}
