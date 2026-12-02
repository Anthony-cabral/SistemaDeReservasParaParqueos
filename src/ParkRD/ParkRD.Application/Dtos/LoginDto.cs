using System.ComponentModel.DataAnnotations;

namespace ParkRD.Application.Dtos
{
    public class LoginDto
    {
        [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
        [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
        [StringLength(254, ErrorMessage = "El correo electrónico admite hasta 254 caracteres.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(128, ErrorMessage = "La contraseña admite hasta 128 caracteres.")]
        public string Password { get; set; } = string.Empty;
    }
}
