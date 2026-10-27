using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    // Um livro agendado para leitura em um grupo
    public class LeituraAgendada
    {
        [Key]
        public int Id { get; set; }

        public int GrupoId { get; set; }
        public Grupo? Grupo { get; set; }

        public int LivroId { get; set; }
        public Livro? Livro { get; set; }

        public DateTime DataInicio { get; set; }

        public DateTime DataFim { get; set; }

        public ICollection<Topico> Topicos { get; set; } = new List<Topico>();
    }
}
