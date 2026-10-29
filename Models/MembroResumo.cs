using System;

namespace Projeto2.Models
{
    // Um membro na lista de membros do grupo
    public class MembroResumo
    {
        public int UsuarioId { get; set; }
        public required string Nome { get; set; }
        public required string NomeUsuario { get; set; }
        public string? FotoPerfilUrl { get; set; }
        public PapelGrupo Papel { get; set; }
        public DateTime DataEntrada { get; set; }
        public bool Ativo { get; set; }
    }
}
