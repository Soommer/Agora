using Agora.Models.Domain;

namespace Agora.Models.Dto
{
    public class PostReturn
    {
        public Guid Id { get; set; }
        public string Title { get; set; }
        public string Body { get; set; }
        public DateTime CreatedDate { get; set; }
        public string UserName { get; set; }

        public bool isOwner { get; set; }

        public List<string> HandsEmails { get; set; }
        public List<bool> HandsValues { get; set; }
        public long Votes { get; set; }

        public Guid ForumId { get; set; }
        public string? ForumName { get; set; }

        public Guid? ImageId { get; set; }
        public Image? Image { get; set; }
        public string UserImage { get; set; }
    }
}
