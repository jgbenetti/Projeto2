using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    // Dados enviados pelo cliente para criar um grupo
    public class CriarGrupo
    {
        [Required(ErrorMessage = "O nome do grupo é obrigatório.")]
        [MaxLength(100, ErrorMessage = "O nome pode ter no máximo 100 caracteres.")]
        public required string Nome { get; set; }

        [MaxLength(1000, ErrorMessage = "A descrição pode ter no máximo 1000 caracteres.")]
        public string? Descricao { get; set; }

        public bool Privado { get; set; } = false;
    }
}
