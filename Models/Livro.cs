using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    public class Livro
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "O título é obrigatório.")]
        [MaxLength(200)]
        public required string Titulo { get; set; }

        [Required(ErrorMessage = "O autor é obrigatório.")]
        [MaxLength(200)]
        public required string Autor { get; set; }

        [MaxLength(13)]
        public string? Isbn { get; set; }

        [MaxLength(500)]
        public string? CapaUrl { get; set; }

        public ICollection<LeituraAgendada> Leituras { get; set; } = new List<LeituraAgendada>();
    }
}
