using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    // Tópico de discussão sobre uma leitura agendada
    public class Topico
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "O título é obrigatório.")]
        [MaxLength(200)]
        public required string Titulo { get; set; }

        public DateTime DataCriacao { get; set; } = DateTime.UtcNow;

        public int LeituraAgendadaId { get; set; }
        public LeituraAgendada? LeituraAgendada { get; set; }

        public int AutorId { get; set; }
        public Usuario? Autor { get; set; }

        public ICollection<Postagem> Postagens { get; set; } = new List<Postagem>();
    }
}
