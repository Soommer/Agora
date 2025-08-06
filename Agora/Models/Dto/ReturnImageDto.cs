using System.ComponentModel.DataAnnotations;


namespace Agora.Models.Dto
{
    public class ReturnImageDto
    {
        [Required]
        public string ImagePath { get; set; }
    }
}
