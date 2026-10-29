using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto2.Data;
using Projeto2.Models;

namespace Projeto2.Controllers
{
    // Código comum dos controllers do fórum: quem está logado e qual o papel dele num grupo
    public abstract class BaseController : ControllerBase
    {
        protected readonly AppDbContext _appDbContext;

        protected BaseController(AppDbContext appDbContext)
        {
            _appDbContext = appDbContext;
        }

        // Id do usuário logado, lido do JWT
        protected int IdLogado => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        // Papel do usuário logado no grupo; null se não for membro
        protected async Task<PapelGrupo?> MeuPapel(int grupoId)
        {
            var id = IdLogado;
            return await _appDbContext.MembrosGrupo
                .Where(m => m.GrupoId == grupoId && m.UsuarioId == id)
                .Select(m => (PapelGrupo?)m.Papel)
                .FirstOrDefaultAsync();
        }

        // Grupo público: qualquer usuário logado lê. Grupo privado: só membros
        protected static bool PodeVer(Grupo grupo, PapelGrupo? papel) => !grupo.Privado || papel != null;

        // Admin e moderadores: apagam postagens/tópicos dos outros e respondem solicitações
        protected static bool PodeModerar(PapelGrupo? papel) => papel == PapelGrupo.Admin || papel == PapelGrupo.Moderador;
    }
}
