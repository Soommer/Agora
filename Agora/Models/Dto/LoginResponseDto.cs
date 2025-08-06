namespace Agora.Models.Dto
{
    public class LoginResponseDto
    {
        public string JwtToken { get; set; }
        public string? RefreshToken { get; set; }

    }
}
