using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto2.Data;
using Projeto2.Models;

namespace Projeto2.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class GrupoController : BaseController
    {
        public GrupoController(AppDbContext appDbContext) : base(appDbContext)
        {
        }

        // Converte grupos em GrupoResumo direto na consulta SQL
        private static IQueryable<GrupoResumo> ParaResumo(IQueryable<Grupo> grupos, int idLogado) =>
            grupos.Select(g => new GrupoResumo
            {
                Id = g.Id,
                Nome = g.Nome,
                Descricao = g.Descricao,
                Privado = g.Privado,
                DataCriacao = g.DataCriacao,
                CriadorNomeUsuario = g.Criador!.NomeUsuario,
                TotalMembros = g.Membros.Count(),
                MeuPapel = g.Membros
                    .Where(m => m.UsuarioId == idLogado)
                    .Select(m => (PapelGrupo?)m.Papel)
                    .FirstOrDefault(),
                SolicitacaoPendente = g.Solicitacoes.Any(s => s.UsuarioId == idLogado),
                SolicitacoesPendentes = g.Membros.Any(m => m.UsuarioId == idLogado && m.Papel == PapelGrupo.Admin)
                    ? g.Solicitacoes.Count()
                    : (int?)null
            });

        // Explorar: todos os grupos (privados aparecem, mas o conteúdo só para membros), com busca opcional (?busca=...)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<GrupoResumo>>> GetGrupos([FromQuery] string? busca)
        {
            var query = _appDbContext.Grupos.AsQueryable();

            if (!string.IsNullOrWhiteSpace(busca))
                query = query.Where(g => g.Nome.Contains(busca));

            var grupos = await ParaResumo(query, IdLogado)
                .OrderByDescending(g => g.TotalMembros)
                .ThenByDescending(g => g.DataCriacao)
                .ToListAsync();

            return Ok(grupos);
        }

        // Grupos dos quais o usuário logado participa
        [HttpGet("meus")]
        public async Task<ActionResult<IEnumerable<GrupoResumo>>> GetMeusGrupos()
        {
            var id = IdLogado;
            var query = _appDbContext.Grupos.Where(g => g.Membros.Any(m => m.UsuarioId == id));

            var grupos = await ParaResumo(query, id)
                .OrderBy(g => g.Nome)
                .ToListAsync();

            return Ok(grupos);
        }

        // Página principal do grupo. Grupo privado também aparece para quem não é membro,
        // mas só com estas informações (leituras, discussões e membros continuam fechados)
        [HttpGet("{id}")]
        public async Task<ActionResult<GrupoResumo>> GetGrupoById(int id)
        {
            var grupo = await ParaResumo(_appDbContext.Grupos.Where(g => g.Id == id), IdLogado)
                .FirstOrDefaultAsync();

            if (grupo == null)
                return NotFound("Grupo não encontrado!");

            return Ok(grupo);
        }

        // Cria o grupo e coloca o criador como Admin
        [HttpPost]
        public async Task<ActionResult<GrupoResumo>> CriarGrupo([FromBody] CriarGrupo dados)
        {
            var grupo = new Grupo
            {
                Nome = dados.Nome.Trim(),
                Descricao = string.IsNullOrWhiteSpace(dados.Descricao) ? null : dados.Descricao.Trim(),
                Privado = dados.Privado,
                CriadorId = IdLogado
            };
            grupo.Membros.Add(new MembroGrupo { UsuarioId = IdLogado, Papel = PapelGrupo.Admin });

            await _appDbContext.Grupos.AddAsync(grupo);
            await _appDbContext.SaveChangesAsync();

            var resumo = await ParaResumo(_appDbContext.Grupos.Where(g => g.Id == grupo.Id), IdLogado).FirstAsync();
            return CreatedAtAction(nameof(GetGrupoById), new { id = grupo.Id }, resumo);
        }

        // Entrar direto: só em grupo público (no privado, é preciso pedir)
        [HttpPost("{id}/entrar")]
        public async Task<IActionResult> Entrar(int id)
        {
            var grupo = await _appDbContext.Grupos.FindAsync(id);
            if (grupo == null)
                return NotFound("Grupo não encontrado!");
            if (grupo.Privado)
                return BadRequest(new { error = "Este grupo é privado: peça para entrar e aguarde o admin aceitar." });

            if (await MeuPapel(id) != null)
                return Conflict(new { error = "Você já participa deste grupo." });

            await _appDbContext.MembrosGrupo.AddAsync(new MembroGrupo { GrupoId = id, UsuarioId = IdLogado });
            await _appDbContext.SaveChangesAsync();

            return Ok(new { success = true });
        }

        [HttpPost("{id}/sair")]
        public async Task<IActionResult> Sair(int id)
        {
            var eu = IdLogado;
            var membro = await _appDbContext.MembrosGrupo
                .Include(m => m.Grupo)
                .FirstOrDefaultAsync(m => m.GrupoId == id && m.UsuarioId == eu);

            if (membro == null)
                return NotFound("Você não participa deste grupo.");

            // Sem o criador o grupo ficaria sem dono
            if (membro.Grupo!.CriadorId == eu)
                return BadRequest(new { error = "O criador não pode sair do próprio grupo." });

            _appDbContext.MembrosGrupo.Remove(membro);
            await _appDbContext.SaveChangesAsync();

            return Ok(new { success = true });
        }

        // ─── Membros ──────────────────────────────────────────────

        // Lista de membros: em grupo privado, só membros veem
        [HttpGet("{id}/membros")]
        public async Task<ActionResult<IEnumerable<MembroResumo>>> GetMembros(int id)
        {
            var grupo = await _appDbContext.Grupos.FindAsync(id);
            if (grupo == null)
                return NotFound("Grupo não encontrado!");
            if (!PodeVer(grupo, await MeuPapel(id)))
                return Forbid();

            var membros = await _appDbContext.MembrosGrupo
                .Where(m => m.GrupoId == id)
                .Select(m => new MembroResumo
                {
                    UsuarioId = m.UsuarioId,
                    Nome = m.Usuario!.Nome,
                    NomeUsuario = m.Usuario.NomeUsuario,
                    FotoPerfilUrl = m.Usuario.FotoPerfilUrl,
                    Papel = m.Papel,
                    DataEntrada = m.DataEntrada,
                    Ativo = m.Usuario.Ativo
                })
                .ToListAsync();

            // Admin primeiro, depois moderadores, depois membros; dentro de cada um, por nome
            return Ok(membros.OrderByDescending(m => m.Papel).ThenBy(m => m.Nome));
        }

        // ─── Solicitações para entrar (grupos privados) ───────────

        // Pede para entrar num grupo privado, com mensagem opcional para o admin
        [HttpPost("{id}/solicitacoes")]
        public async Task<IActionResult> PedirParaEntrar(int id, [FromBody] PedirEntrada dados)
        {
            var eu = IdLogado;
            var grupo = await _appDbContext.Grupos.FindAsync(id);
            if (grupo == null)
                return NotFound("Grupo não encontrado!");
            if (!grupo.Privado)
                return BadRequest(new { error = "Este grupo é público: você pode entrar direto." });
            if (await MeuPapel(id) != null)
                return Conflict(new { error = "Você já participa deste grupo." });
            if (await _appDbContext.SolicitacoesEntrada.AnyAsync(s => s.GrupoId == id && s.UsuarioId == eu))
                return Conflict(new { error = "Você já pediu para entrar. Aguarde o admin responder." });

            await _appDbContext.SolicitacoesEntrada.AddAsync(new SolicitacaoEntrada
            {
                GrupoId = id,
                UsuarioId = eu,
                Mensagem = string.IsNullOrWhiteSpace(dados.Mensagem) ? null : dados.Mensagem.Trim()
            });
            await _appDbContext.SaveChangesAsync();

            return StatusCode(201, new { success = true });
        }

        // Desiste do próprio pedido
        [HttpDelete("{id}/solicitacoes/minha")]
        public async Task<IActionResult> CancelarMinhaSolicitacao(int id)
        {
            var eu = IdLogado;
            var solicitacao = await _appDbContext.SolicitacoesEntrada
                .FirstOrDefaultAsync(s => s.GrupoId == id && s.UsuarioId == eu);

            if (solicitacao == null)
                return NotFound("Você não tem solicitação pendente neste grupo.");

            _appDbContext.SolicitacoesEntrada.Remove(solicitacao);
            await _appDbContext.SaveChangesAsync();

            return Ok(new { success = true });
        }

        // Solicitações pendentes, mais antigas primeiro (só o admin)
        [HttpGet("{id}/solicitacoes")]
        public async Task<ActionResult<IEnumerable<SolicitacaoResumo>>> GetSolicitacoes(int id)
        {
            if (await _appDbContext.Grupos.FindAsync(id) == null)
                return NotFound("Grupo não encontrado!");
            if (await MeuPapel(id) != PapelGrupo.Admin)
                return Forbid();

            var solicitacoes = await _appDbContext.SolicitacoesEntrada
                .Where(s => s.GrupoId == id)
                .OrderBy(s => s.DataSolicitacao)
                .Select(s => new SolicitacaoResumo
                {
                    Id = s.Id,
                    UsuarioId = s.UsuarioId,
                    Nome = s.Usuario!.Nome,
                    NomeUsuario = s.Usuario.NomeUsuario,
                    FotoPerfilUrl = s.Usuario.FotoPerfilUrl,
                    Mensagem = s.Mensagem,
                    DataSolicitacao = s.DataSolicitacao
                })
                .ToListAsync();

            return Ok(solicitacoes);
        }

        // Aceita: a pessoa vira membro e a solicitação some (só o admin)
        [HttpPost("{id}/solicitacoes/{solicitacaoId}/aceitar")]
        public async Task<IActionResult> AceitarSolicitacao(int id, int solicitacaoId)
        {
            if (await MeuPapel(id) != PapelGrupo.Admin)
                return Forbid();

            var solicitacao = await _appDbContext.SolicitacoesEntrada
                .Include(s => s.Usuario)
                .FirstOrDefaultAsync(s => s.Id == solicitacaoId && s.GrupoId == id);
            if (solicitacao == null)
                return NotFound("Solicitação não encontrada!");

            _appDbContext.SolicitacoesEntrada.Remove(solicitacao);

            // Conta desativada depois do pedido: só descarta a solicitação
            if (!solicitacao.Usuario!.Ativo)
            {
                await _appDbContext.SaveChangesAsync();
                return BadRequest(new { error = "Esta conta foi desativada; a solicitação foi removida." });
            }

            await _appDbContext.MembrosGrupo.AddAsync(new MembroGrupo { GrupoId = id, UsuarioId = solicitacao.UsuarioId });
            await _appDbContext.SaveChangesAsync();

            return Ok(new { success = true });
        }

        // Recusa: a solicitação some e a pessoa pode pedir de novo depois (só o admin)
        [HttpPost("{id}/solicitacoes/{solicitacaoId}/recusar")]
        public async Task<IActionResult> RecusarSolicitacao(int id, int solicitacaoId)
        {
            if (await MeuPapel(id) != PapelGrupo.Admin)
                return Forbid();

            var solicitacao = await _appDbContext.SolicitacoesEntrada
                .FirstOrDefaultAsync(s => s.Id == solicitacaoId && s.GrupoId == id);
            if (solicitacao == null)
                return NotFound("Solicitação não encontrada!");

            _appDbContext.SolicitacoesEntrada.Remove(solicitacao);
            await _appDbContext.SaveChangesAsync();

            return Ok(new { success = true });
        }
    }
}
