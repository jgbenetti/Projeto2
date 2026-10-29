using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    // Dados enviados pelo cliente para criar uma conta
    public class Cadastro
    {
        [Required(ErrorMessage = "O nome é obrigatório.")]
        [MaxLength(100)]
        public required string Nome { get; set; }

        [Required(ErrorMessage = "O nome de usuário é obrigatório.")]
        [MaxLength(30)]
        [RegularExpression(@"^[A-Za-z0-9_.]{3,30}$", ErrorMessage = "O nome de usuário deve ter de 3 a 30 caracteres: letras, números, _ ou ponto.")]
        public required string NomeUsuario { get; set; }

        [Required(ErrorMessage = "O email é obrigatório.")]
        [EmailAddress(ErrorMessage = "Email inválido.")]
        [MaxLength(255)]
        public required string Email { get; set; }

        // Senha em texto puro: é convertida em hash antes de salvar
        [Required(ErrorMessage = "A senha é obrigatória.")]
        [MinLength(8, ErrorMessage = "A senha deve ter pelo menos 8 caracteres.")]
        public required string Senha { get; set; }
    }
}
