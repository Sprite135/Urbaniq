using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Application.DTOs.Identity
{
    public class UpdateProfileRequestDto
    {
        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = null!;

        [Range(1, 150)]
        public int? Age { get; set; }

        [Required]
        [EmailAddress]
        [MaxLength(100, ErrorMessage = "El correo no puede superar 100 caracteres.")]
        public string Email { get; set; } = null!;
    }
}
