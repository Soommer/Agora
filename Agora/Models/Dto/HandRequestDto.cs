namespace Agora.Models.Dto
{
    public class HandRequestDto
    {
        public Guid PostId { get; set; }
        public string UserEmail { get; set; } = "";
        public bool UpOrDown { get; set; }
    }
}
