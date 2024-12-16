namespace Agora.Models.Dto
{
    public class AddPostDto
    {
        public string Title { get; set; }
        public string Body { get; set; }


        public Guid ForumId { get; set; }
    }
}
