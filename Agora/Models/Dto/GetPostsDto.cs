using Agora.Models.Domain;

namespace Agora.Models.Dto
{
    public class GetPostsDto
    { 
        public List<PostReturn> Posts { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
