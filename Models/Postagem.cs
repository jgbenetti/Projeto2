using System;
using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    // Uma resposta dentro de um tópico
    public class Postagem
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "O conteúdo é obrigatório.")]
        [MaxLength(10000)]
        public required string Conteudo { get; set; }

        public DateTime DataCriacao { get; set; } = DateTime.UtcNow;

        public DateTime? DataEdicao { get; set; }

        // Marcada pelo autor: o texto aparece borrado até o leitor clicar
        public bool Spoiler { get; set; } = false;

        public int TopicoId { get; set; }
        public Topico? Topico { get; set; }

        public int AutorId { get; set; }
        public Usuario? Autor { get; set; }
    }
}
