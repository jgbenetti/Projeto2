using System;

namespace Projeto2.Models
{
    // Um tópico na lista de tópicos de uma leitura
    public class TopicoResumo
    {
        public int Id { get; set; }
        public required string Titulo { get; set; }
        public DateTime DataCriacao { get; set; }
        public required string AutorNomeUsuario { get; set; }
        public int TotalRespostas { get; set; }             // sem contar a mensagem inicial
        public DateTime UltimaAtividade { get; set; }
        public string? UltimoAutorNomeUsuario { get; set; }
    }
}
