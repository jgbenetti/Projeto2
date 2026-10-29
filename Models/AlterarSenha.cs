using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    // Troca de senha: pede a atual para confirmar que é o dono da conta
    public class AlterarSenha
    {
        [Required(ErrorMessage = "Informe a senha atual.")]
        public required string SenhaAtual { get; set; }

        [Required(ErrorMessage = "Informe a nova senha.")]
        [MinLength(8, ErrorMessage = "A nova senha deve ter pelo menos 8 caracteres.")]
        public required string NovaSenha { get; set; }
    }
}
