using Agora.Models.Domain;

namespace Agora.Models.Dto
{
    public class GetCommentsDto
    {
        public List<ReturnCommentDto> Comments { get; set; }
        public List<Image?> Images { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string Filter {  get; set; }
    }
}
