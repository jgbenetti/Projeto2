using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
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
    public class GrupoController : ControllerBase
    {
        private readonly AppDbContext _appDbContext;

        public GrupoController(AppDbContext appDbContext)
        {
            _appDbContext = appDbContext;
        }

        // Id do usuário logado, lido do JWT
        private int IdLogado => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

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
                    .FirstOrDefault()
            });

        // Explorar: grupos públicos, com busca opcional pelo nome (?busca=...)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<GrupoResumo>>> GetGrupos([FromQuery] string? busca)
        {
            var query = _appDbContext.Grupos.Where(g => !g.Privado);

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

        [HttpGet("{id}")]
        public async Task<ActionResult<GrupoResumo>> GetGrupoById(int id)
        {
            var grupo = await ParaResumo(_appDbContext.Grupos.Where(g => g.Id == id), IdLogado)
                .FirstOrDefaultAsync();

            // Grupo privado só aparece para quem é membro
            if (grupo == null || (grupo.Privado && grupo.MeuPapel == null))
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

        [HttpPost("{id}/entrar")]
        public async Task<IActionResult> Entrar(int id)
        {
            var grupo = await _appDbContext.Grupos.FindAsync(id);
            if (grupo == null || grupo.Privado)
                return NotFound("Grupo não encontrado!");

            bool jaMembro = await _appDbContext.MembrosGrupo.AnyAsync(m => m.GrupoId == id && m.UsuarioId == IdLogado);
            if (jaMembro)
                return Conflict(new { error = "Você já participa deste grupo." });

            await _appDbContext.MembrosGrupo.AddAsync(new MembroGrupo { GrupoId = id, UsuarioId = IdLogado });
            await _appDbContext.SaveChangesAsync();

            return Ok(new { success = true });
        }

        [HttpPost("{id}/sair")]
        public async Task<IActionResult> Sair(int id)
        {
            var membro = await _appDbContext.MembrosGrupo
                .Include(m => m.Grupo)
                .FirstOrDefaultAsync(m => m.GrupoId == id && m.UsuarioId == IdLogado);

            if (membro == null)
                return NotFound("Você não participa deste grupo.");

            // Sem o criador o grupo ficaria sem dono
            if (membro.Grupo!.CriadorId == IdLogado)
                return BadRequest(new { error = "O criador não pode sair do próprio grupo." });

            _appDbContext.MembrosGrupo.Remove(membro);
            await _appDbContext.SaveChangesAsync();

            return Ok(new { success = true });
        }
    }
}
