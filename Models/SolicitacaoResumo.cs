using System;

namespace Projeto2.Models
{
    // Uma solicitação pendente, como o admin vê
    public class SolicitacaoResumo
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public required string Nome { get; set; }
        public required string NomeUsuario { get; set; }
        public string? FotoPerfilUrl { get; set; }
        public string? Mensagem { get; set; }
        public DateTime DataSolicitacao { get; set; }
    }
}
