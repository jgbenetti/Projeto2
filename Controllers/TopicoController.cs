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
    public class TopicoController : BaseController
    {
        public TopicoController(AppDbContext appDbContext) : base(appDbContext)
        {
        }

        // ─── Tópicos de uma leitura ───────────────────────────────

        [HttpGet("/api/Leitura/{leituraId}/topicos")]
        public async Task<ActionResult<IEnumerable<TopicoResumo>>> GetTopicos(int leituraId)
        {
            var leitura = await _appDbContext.LeiturasAgendadas.Include(l => l.Grupo).FirstOrDefaultAsync(l => l.Id == leituraId);
            if (leitura == null || !PodeVer(leitura.Grupo!, await MeuPapel(leitura.GrupoId)))
                return NotFound("Leitura não encontrada!");

            var topicos = await _appDbContext.Topicos
                .Where(t => t.LeituraAgendadaId == leituraId)
                .Select(t => new TopicoResumo
                {
                    Id = t.Id,
                    Titulo = t.Titulo,
                    DataCriacao = t.DataCriacao,
                    AutorNomeUsuario = t.Autor!.NomeUsuario,
                    TotalRespostas = t.Postagens.Count() - 1,
                    UltimaAtividade = t.Postagens.Max(p => (DateTime?)p.DataCriacao) ?? t.DataCriacao,
                    UltimoAutorNomeUsuario = t.Postagens
                        .OrderByDescending(p => p.DataCriacao).ThenByDescending(p => p.Id)
                        .Select(p => p.Autor!.NomeUsuario)
                        .FirstOrDefault()
                })
                .OrderByDescending(t => t.UltimaAtividade)
                .ToListAsync();

            // Datas calculadas no SQL (Max) não passam pelo conversor de UTC
            topicos.ForEach(t => t.UltimaAtividade = DateTime.SpecifyKind(t.UltimaAtividade, DateTimeKind.Utc));

            return Ok(topicos);
        }

        // Cria o tópico junto com a mensagem inicial (só membros)
        [HttpPost("/api/Leitura/{leituraId}/topicos")]
        public async Task<ActionResult<TopicoDetalhe>> CriarTopico(int leituraId, [FromBody] CriarTopico dados)
        {
            var leitura = await _appDbContext.LeiturasAgendadas.Include(l => l.Grupo).FirstOrDefaultAsync(l => l.Id == leituraId);
            var papel = leitura == null ? null : await MeuPapel(leitura.GrupoId);

            if (leitura == null || !PodeVer(leitura.Grupo!, papel))
                return NotFound("Leitura não encontrada!");
            if (papel == null)
                return Forbid();

            if (string.IsNullOrWhiteSpace(dados.Titulo) || string.IsNullOrWhiteSpace(dados.Conteudo))
                return BadRequest(new { error = "Título e mensagem não podem ficar em branco." });

            var topico = new Topico
            {
                Titulo = dados.Titulo.Trim(),
                LeituraAgendadaId = leituraId,
                AutorId = IdLogado
            };
            topico.Postagens.Add(new Postagem
            {
                Conteudo = dados.Conteudo.Trim(),
                Spoiler = dados.Spoiler,
                AutorId = IdLogado,
                DataCriacao = topico.DataCriacao
            });

            await _appDbContext.Topicos.AddAsync(topico);
            await _appDbContext.SaveChangesAsync();

            return CreatedAtAction(nameof(GetTopico), new { id = topico.Id }, await MontarDetalhe(topico.Id));
        }

        // ─── Um tópico ────────────────────────────────────────────

        [HttpGet("{id}")]
        public async Task<ActionResult<TopicoDetalhe>> GetTopico(int id)
        {
            var detalhe = await MontarDetalhe(id);
            if (detalhe == null)
                return NotFound("Tópico não encontrado!");

            return Ok(detalhe);
        }

        // Responde no tópico (só membros)
        [HttpPost("{id}/postagens")]
        public async Task<ActionResult<PostagemResumo>> Responder(int id, [FromBody] EscreverPostagem dados)
        {
            var topico = await _appDbContext.Topicos
                .Include(t => t.LeituraAgendada).ThenInclude(l => l!.Grupo)
                .FirstOrDefaultAsync(t => t.Id == id);
            var papel = topico == null ? null : await MeuPapel(topico.LeituraAgendada!.GrupoId);

            if (topico == null || !PodeVer(topico.LeituraAgendada!.Grupo!, papel))
                return NotFound("Tópico não encontrado!");
            if (papel == null)
                return Forbid();

            if (string.IsNullOrWhiteSpace(dados.Conteudo))
                return BadRequest(new { error = "A mensagem não pode ficar em branco." });

            var postagem = new Postagem
            {
                Conteudo = dados.Conteudo.Trim(),
                Spoiler = dados.Spoiler,
                TopicoId = id,
                AutorId = IdLogado
            };
            await _appDbContext.Postagens.AddAsync(postagem);
            await _appDbContext.SaveChangesAsync();

            var detalhe = await MontarDetalhe(id);
            return StatusCode(201, detalhe!.Postagens.First(p => p.Id == postagem.Id));
        }

        // Apaga o tópico e todas as postagens dele (autor do tópico ou admin)
        [HttpDelete("{id}")]
        public async Task<IActionResult> ApagarTopico(int id)
        {
            var topico = await _appDbContext.Topicos
                .Include(t => t.LeituraAgendada).ThenInclude(l => l!.Grupo)
                .FirstOrDefaultAsync(t => t.Id == id);
            var papel = topico == null ? null : await MeuPapel(topico.LeituraAgendada!.GrupoId);

            if (topico == null || !PodeVer(topico.LeituraAgendada!.Grupo!, papel))
                return NotFound("Tópico não encontrado!");
            if (topico.AutorId != IdLogado && papel != PapelGrupo.Admin)
                return Forbid();

            _appDbContext.Topicos.Remove(topico);
            await _appDbContext.SaveChangesAsync();

            return Ok(new { success = true });
        }

        // Monta o tópico com as postagens e as permissões do usuário logado; null se ele não puder ver
        private async Task<TopicoDetalhe?> MontarDetalhe(int id)
        {
            var topico = await _appDbContext.Topicos
                .Include(t => t.Autor)
                .Include(t => t.LeituraAgendada).ThenInclude(l => l!.Grupo)
                .Include(t => t.LeituraAgendada).ThenInclude(l => l!.Livro)
                .Include(t => t.Postagens).ThenInclude(p => p.Autor)
                .AsSplitQuery()
                .FirstOrDefaultAsync(t => t.Id == id);

            if (topico == null)
                return null;

            var leitura = topico.LeituraAgendada!;
            var papel = await MeuPapel(leitura.GrupoId);
            if (!PodeVer(leitura.Grupo!, papel))
                return null;

            var eu = IdLogado;
            bool admin = papel == PapelGrupo.Admin;
            var postagens = topico.Postagens.OrderBy(p => p.DataCriacao).ThenBy(p => p.Id).ToList();
            int primeiraId = postagens.First().Id;

            return new TopicoDetalhe
            {
                Id = topico.Id,
                Titulo = topico.Titulo,
                DataCriacao = topico.DataCriacao,
                AutorNomeUsuario = topico.Autor!.NomeUsuario,
                LeituraId = leitura.Id,
                LivroTitulo = leitura.Livro!.Titulo,
                GrupoId = leitura.GrupoId,
                GrupoNome = leitura.Grupo!.Nome,
                PodeResponder = papel != null,
                PodeApagarTopico = topico.AutorId == eu || admin,
                Postagens = postagens.Select(p => new PostagemResumo
                {
                    Id = p.Id,
                    Conteudo = p.Conteudo,
                    Spoiler = p.Spoiler,
                    DataCriacao = p.DataCriacao,
                    DataEdicao = p.DataEdicao,
                    AutorId = p.AutorId,
                    AutorNome = p.Autor!.Nome,
                    AutorFotoUrl = p.Autor.FotoPerfilUrl,
                    AutorNomeUsuario = p.Autor.NomeUsuario,
                    AutorAtivo = p.Autor.Ativo,
                    EhPrimeira = p.Id == primeiraId,
                    PodeEditar = p.AutorId == eu,
                    PodeExcluir = p.Id != primeiraId && (p.AutorId == eu || admin)
                }).ToList()
            };
        }
    }
}
