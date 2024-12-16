namespace Agora.Models.Domain
{
    public class Comment
    {
        public Guid Id { get; set; }
        public string Body { get; set; }
        public DateTime CreatedDate { get; set; }
        public string UserEmail { get; set; }

        public List<string> HandsEmails { get; set; }
        public List<bool> HandsValue { get; set; }
        public long Votes { get; set; }

        public Guid PostId { get; set; }
        public Post Post { get; set; }


    }
}
