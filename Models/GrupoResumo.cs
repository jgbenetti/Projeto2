using System;

namespace Projeto2.Models
{
    // O que a API devolve sobre um grupo
    public class GrupoResumo
    {
        public int Id { get; set; }
        public required string Nome { get; set; }
        public string? Descricao { get; set; }
        public bool Privado { get; set; }
        public DateTime DataCriacao { get; set; }
        public required string CriadorNomeUsuario { get; set; }
        public int TotalMembros { get; set; }

        // Papel do usuário logado no grupo; null se ele não for membro
        public PapelGrupo? MeuPapel { get; set; }

        // O usuário logado já pediu para entrar e está esperando
        public bool SolicitacaoPendente { get; set; }

        // Quantas solicitações esperam resposta; só vem para o admin (null para os outros)
        public int? SolicitacoesPendentes { get; set; }
    }
}
