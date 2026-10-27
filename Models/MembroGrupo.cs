using System;

namespace Projeto2.Models
{
    public enum PapelGrupo
    {
        Membro = 0,
        Moderador = 1,
        Admin = 2
    }

    // Liga usuários a grupos (muitos-para-muitos). Chave: (UsuarioId, GrupoId)
    public class MembroGrupo
    {
        public int UsuarioId { get; set; }
        public Usuario? Usuario { get; set; }

        public int GrupoId { get; set; }
        public Grupo? Grupo { get; set; }

        public PapelGrupo Papel { get; set; } = PapelGrupo.Membro;

        public DateTime DataEntrada { get; set; } = DateTime.UtcNow;
    }
}
