using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text.RegularExpressions;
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
    public class LeituraController : ControllerBase
    {
        private readonly AppDbContext _appDbContext;

        public LeituraController(AppDbContext appDbContext)
        {
            _appDbContext = appDbContext;
        }

        // Id do usuário logado, lido do JWT
        private int IdLogado => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        // "Hoje" no horário de Brasília, mesmo que o servidor esteja em outro fuso (ex.: UTC)
        private static readonly TimeZoneInfo FusoBrasil = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        private static DateOnly Hoje => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, FusoBrasil));

        // Papel do usuário logado no grupo; null se não for membro
        private async Task<PapelGrupo?> MeuPapel(int grupoId)
        {
            var id = IdLogado;
            return await _appDbContext.MembrosGrupo
                .Where(m => m.GrupoId == grupoId && m.UsuarioId == id)
                .Select(m => (PapelGrupo?)m.Papel)
                .FirstOrDefaultAsync();
        }

        // Status, dias e progresso são calculados aqui, a partir de hoje
        private static LeituraResumo ParaResumo(LeituraAgendada l, DateOnly hoje)
        {
            var resumo = new LeituraResumo
            {
                Id = l.Id,
                GrupoId = l.GrupoId,
                GrupoNome = l.Grupo!.Nome,
                LivroId = l.LivroId,
                LivroTitulo = l.Livro!.Titulo,
                LivroAutor = l.Livro.Autor,
                LivroIsbn = l.Livro.Isbn,
                LivroCapaUrl = l.Livro.CapaUrl,
                DataInicio = l.DataInicio,
                DataFim = l.DataFim,
                TotalTopicos = l.Topicos.Count
            };

            if (hoje < l.DataInicio)
            {
                resumo.Status = StatusLeitura.Proxima;
                resumo.DiasParaComecar = l.DataInicio.DayNumber - hoje.DayNumber;
            }
            else if (hoje > l.DataFim)
            {
                resumo.Status = StatusLeitura.Encerrada;
            }
            else
            {
                int total = l.DataFim.DayNumber - l.DataInicio.DayNumber;
                int passados = hoje.DayNumber - l.DataInicio.DayNumber;
                resumo.Status = StatusLeitura.EmAndamento;
                resumo.DiasRestantes = l.DataFim.DayNumber - hoje.DayNumber;
                resumo.Progresso = total == 0 ? 100 : passados * 100 / total;
            }

            return resumo;
        }

        // Em andamento (acaba antes primeiro), depois próximas (começa antes primeiro), depois encerradas (mais recente primeiro)
        private static IEnumerable<LeituraResumo> Ordenar(IEnumerable<LeituraResumo> leituras) =>
            leituras
                .OrderBy(l => l.Status == StatusLeitura.EmAndamento ? 0 : l.Status == StatusLeitura.Proxima ? 1 : 2)
                .ThenBy(l => l.Status == StatusLeitura.EmAndamento ? l.DataFim.DayNumber
                           : l.Status == StatusLeitura.Proxima ? l.DataInicio.DayNumber
                           : -l.DataFim.DayNumber);

        private IQueryable<LeituraAgendada> LeiturasComDados() =>
            _appDbContext.LeiturasAgendadas.Include(l => l.Grupo).Include(l => l.Livro).Include(l => l.Topicos);

        // Tira traços e espaços; aceita ISBN-10 (pode terminar em X) ou ISBN-13
        private static string? NormalizarIsbn(string? isbn, out bool valido)
        {
            valido = true;
            if (string.IsNullOrWhiteSpace(isbn)) return null;

            var limpo = isbn.Replace("-", "").Replace(" ", "").ToUpperInvariant();
            valido = Regex.IsMatch(limpo, @"^(\d{9}[\dX]|\d{13})$");
            return limpo;
        }

        // ─── Leituras de um grupo ─────────────────────────────────

        // Agenda uma leitura no grupo (só o admin)
        [HttpPost("/api/Grupo/{grupoId}/leituras")]
        public async Task<ActionResult<LeituraResumo>> Agendar(int grupoId, [FromBody] AgendarLeitura dados)
        {
            var grupo = await _appDbContext.Grupos.FindAsync(grupoId);
            var papel = await MeuPapel(grupoId);

            if (grupo == null || (grupo.Privado && papel == null))
                return NotFound("Grupo não encontrado!");
            if (papel != PapelGrupo.Admin)
                return Forbid();

            var inicio = dados.DataInicio!.Value;
            var fim = dados.DataFim!.Value;

            if (inicio < Hoje)
                return BadRequest(new { error = "A leitura não pode começar no passado." });
            if (fim <= inicio)
                return BadRequest(new { error = "A data de fim deve ser depois da data de início." });

            var isbn = NormalizarIsbn(dados.Isbn, out bool isbnValido);
            if (!isbnValido)
                return BadRequest(new { error = "ISBN inválido. Use 10 ou 13 dígitos (traços são aceitos)." });

            var titulo = dados.Titulo.Trim();
            var autor = dados.Autor.Trim();
            var capaUrl = string.IsNullOrWhiteSpace(dados.CapaUrl) ? null : dados.CapaUrl.Trim();

            // Reaproveita o livro se já existir (pelo ISBN, ou por título + autor)
            var livro = isbn != null
                ? await _appDbContext.Livros.FirstOrDefaultAsync(l => l.Isbn == isbn)
                : await _appDbContext.Livros.FirstOrDefaultAsync(l => l.Titulo == titulo && l.Autor == autor);

            if (livro == null)
            {
                livro = new Livro
                {
                    Titulo = titulo,
                    Autor = autor,
                    Isbn = isbn,
                    // Sem capa informada: tenta a do Open Library pelo ISBN (default=false → 404 se não existir)
                    CapaUrl = capaUrl ?? (isbn != null ? $"https://covers.openlibrary.org/b/isbn/{isbn}-M.jpg?default=false" : null)
                };
                await _appDbContext.Livros.AddAsync(livro);
            }
            else if (livro.CapaUrl == null && capaUrl != null)
            {
                livro.CapaUrl = capaUrl;
            }

            var leitura = new LeituraAgendada { GrupoId = grupoId, Livro = livro, DataInicio = inicio, DataFim = fim };
            await _appDbContext.LeiturasAgendadas.AddAsync(leitura);
            await _appDbContext.SaveChangesAsync();

            var criada = await LeiturasComDados().FirstAsync(l => l.Id == leitura.Id);
            return CreatedAtAction(nameof(GetLeitura), new { id = leitura.Id }, ParaResumo(criada, Hoje));
        }

        // Todas as leituras de um grupo (em andamento, próximas e encerradas)
        [HttpGet("/api/Grupo/{grupoId}/leituras")]
        public async Task<ActionResult<IEnumerable<LeituraResumo>>> GetLeiturasDoGrupo(int grupoId)
        {
            var grupo = await _appDbContext.Grupos.FindAsync(grupoId);
            if (grupo == null || (grupo.Privado && await MeuPapel(grupoId) == null))
                return NotFound("Grupo não encontrado!");

            var hoje = Hoje;
            var leituras = await LeiturasComDados().Where(l => l.GrupoId == grupoId).ToListAsync();
            return Ok(Ordenar(leituras.Select(l => ParaResumo(l, hoje))));
        }

        // ─── Leituras do usuário logado ───────────────────────────

        // Leituras em andamento e próximas de todos os meus grupos (para o dashboard)
        [HttpGet("minhas")]
        public async Task<ActionResult<IEnumerable<LeituraResumo>>> GetMinhasLeituras()
        {
            var id = IdLogado;
            var hoje = Hoje;

            var leituras = await LeiturasComDados()
                .Where(l => l.DataFim >= hoje && l.Grupo!.Membros.Any(m => m.UsuarioId == id))
                .ToListAsync();

            return Ok(Ordenar(leituras.Select(l => ParaResumo(l, hoje))));
        }

        // ─── Uma leitura ──────────────────────────────────────────

        [HttpGet("{id}")]
        public async Task<ActionResult<LeituraResumo>> GetLeitura(int id)
        {
            var leitura = await LeiturasComDados().FirstOrDefaultAsync(l => l.Id == id);
            if (leitura == null || (leitura.Grupo!.Privado && await MeuPapel(leitura.GrupoId) == null))
                return NotFound("Leitura não encontrada!");

            return Ok(ParaResumo(leitura, Hoje));
        }

        // Muda as datas (só o admin do grupo)
        [HttpPut("{id}")]
        public async Task<ActionResult<LeituraResumo>> AtualizarDatas(int id, [FromBody] AtualizarLeitura dados)
        {
            var leitura = await LeiturasComDados().FirstOrDefaultAsync(l => l.Id == id);
            var papel = leitura == null ? null : await MeuPapel(leitura.GrupoId);

            if (leitura == null || (leitura.Grupo!.Privado && papel == null))
                return NotFound("Leitura não encontrada!");
            if (papel != PapelGrupo.Admin)
                return Forbid();

            var hoje = Hoje;
            var inicio = dados.DataInicio!.Value;
            var fim = dados.DataFim!.Value;

            if (leitura.DataFim < hoje)
                return BadRequest(new { error = "Uma leitura encerrada não pode ser alterada." });
            // Leitura já em andamento pode manter o início no passado, mas não mover para o passado
            if (inicio != leitura.DataInicio && inicio < hoje)
                return BadRequest(new { error = "A leitura não pode começar no passado." });
            if (fim <= inicio)
                return BadRequest(new { error = "A data de fim deve ser depois da data de início." });
            if (fim < hoje)
                return BadRequest(new { error = "A data de fim não pode estar no passado." });

            leitura.DataInicio = inicio;
            leitura.DataFim = fim;
            await _appDbContext.SaveChangesAsync();

            return Ok(ParaResumo(leitura, hoje));
        }

        // Cancela a leitura (só o admin do grupo)
        [HttpDelete("{id}")]
        public async Task<IActionResult> Cancelar(int id)
        {
            var leitura = await LeiturasComDados().FirstOrDefaultAsync(l => l.Id == id);
            var papel = leitura == null ? null : await MeuPapel(leitura.GrupoId);

            if (leitura == null || (leitura.Grupo!.Privado && papel == null))
                return NotFound("Leitura não encontrada!");
            if (papel != PapelGrupo.Admin)
                return Forbid();

            _appDbContext.LeiturasAgendadas.Remove(leitura);
            await _appDbContext.SaveChangesAsync();

            return Ok(new { success = true });
        }
    }
}
