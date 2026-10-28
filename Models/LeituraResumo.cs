using System;

namespace Projeto2.Models
{
    public enum StatusLeitura
    {
        Proxima,
        EmAndamento,
        Encerrada
    }

    // O que a API devolve sobre uma leitura agendada
    public class LeituraResumo
    {
        public int Id { get; set; }

        public int GrupoId { get; set; }
        public required string GrupoNome { get; set; }

        public int LivroId { get; set; }
        public required string LivroTitulo { get; set; }
        public required string LivroAutor { get; set; }
        public string? LivroIsbn { get; set; }
        public string? LivroCapaUrl { get; set; }

        public DateOnly DataInicio { get; set; }
        public DateOnly DataFim { get; set; }

        public int TotalTopicos { get; set; }

        // Calculados a partir da data de hoje (não ficam no banco)
        public StatusLeitura Status { get; set; }
        public int? DiasParaComecar { get; set; }   // só em Proxima
        public int? DiasRestantes { get; set; }     // só em EmAndamento (0 = último dia)
        public int? Progresso { get; set; }         // só em EmAndamento, de 0 a 100
    }
}
