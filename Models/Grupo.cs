using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    public class Grupo
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "O nome do grupo é obrigatório.")]
        [MaxLength(100)]
        public required string Nome { get; set; }

        [MaxLength(1000)]
        public string? Descricao { get; set; }

        public bool Privado { get; set; } = false;

        public DateTime DataCriacao { get; set; } = DateTime.UtcNow;

        public int CriadorId { get; set; }
        public Usuario? Criador { get; set; }

        public ICollection<MembroGrupo> Membros { get; set; } = new List<MembroGrupo>();
        public ICollection<LeituraAgendada> Leituras { get; set; } = new List<LeituraAgendada>();
        public ICollection<SolicitacaoEntrada> Solicitacoes { get; set; } = new List<SolicitacaoEntrada>();
    }
}
