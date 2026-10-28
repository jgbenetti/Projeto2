using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    // Novo tópico: título + mensagem inicial (que vira a primeira postagem)
    public class CriarTopico
    {
        [Required(ErrorMessage = "O título é obrigatório.")]
        [MaxLength(200, ErrorMessage = "O título pode ter no máximo 200 caracteres.")]
        public required string Titulo { get; set; }

        [Required(ErrorMessage = "A mensagem é obrigatória.")]
        [MaxLength(10000, ErrorMessage = "A mensagem pode ter no máximo 10000 caracteres.")]
        public required string Conteudo { get; set; }

        public bool Spoiler { get; set; } = false;
    }
}
