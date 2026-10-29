using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    // Campos do perfil que o próprio usuário pode alterar
    public class AtualizarUsuario
    {
        [Required(ErrorMessage = "O nome é obrigatório.")]
        [MaxLength(100)]
        public required string Nome { get; set; }

        [Required(ErrorMessage = "O nome de usuário é obrigatório.")]
        [MaxLength(30)]
        [RegularExpression(@"^[A-Za-z0-9_.]{3,30}$", ErrorMessage = "O nome de usuário deve ter de 3 a 30 caracteres: letras, números, _ ou ponto.")]
        public required string NomeUsuario { get; set; }

        [MaxLength(500)]
        public string? FotoPerfilUrl { get; set; }

        [MaxLength(500)]
        public string? Bio { get; set; }

        [MaxLength(200)]
        public string? GenerosFavoritos { get; set; }
    }
}
