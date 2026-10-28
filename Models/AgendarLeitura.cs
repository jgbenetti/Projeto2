using System;
using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    // Dados enviados pelo admin para agendar uma leitura (livro + período)
    public class AgendarLeitura
    {
        [Required(ErrorMessage = "O título do livro é obrigatório.")]
        [MaxLength(200, ErrorMessage = "O título pode ter no máximo 200 caracteres.")]
        public required string Titulo { get; set; }

        [Required(ErrorMessage = "O autor é obrigatório.")]
        [MaxLength(200, ErrorMessage = "O autor pode ter no máximo 200 caracteres.")]
        public required string Autor { get; set; }

        // Opcional; se vier, usamos para achar o livro já cadastrado e buscar a capa
        public string? Isbn { get; set; }

        [MaxLength(500)]
        public string? CapaUrl { get; set; }

        [Required(ErrorMessage = "A data de início é obrigatória.")]
        public DateOnly? DataInicio { get; set; }

        [Required(ErrorMessage = "A data de fim é obrigatória.")]
        public DateOnly? DataFim { get; set; }
    }
}
