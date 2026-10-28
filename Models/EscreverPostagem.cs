using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    // Usado para responder num tópico e para editar uma postagem
    public class EscreverPostagem
    {
        [Required(ErrorMessage = "A mensagem é obrigatória.")]
        [MaxLength(10000, ErrorMessage = "A mensagem pode ter no máximo 10000 caracteres.")]
        public required string Conteudo { get; set; }

        public bool Spoiler { get; set; } = false;
    }
}
