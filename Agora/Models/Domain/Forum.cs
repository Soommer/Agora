namespace Agora.Models.Domain
{
    public class Forum
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int Users {  get; set; }
        public List<string>? UsersList { get; set; }
        public string BannerUrl { get; set; }
        public string MiniatureUrl {  get; set; } 
        public DateTime CreatedAt { get; set; } 
        public string CreatedByUserId { get; set; }
    }
}
