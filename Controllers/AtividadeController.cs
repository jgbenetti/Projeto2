using System;
using System.Collections.Generic;
using System.Linq;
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
    public class AtividadeController : BaseController
    {
        public AtividadeController(AppDbContext appDbContext) : base(appDbContext)
        {
        }

        // Postagens mais recentes nos grupos do usuário logado (?limite=10, até 50)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<AtividadeItem>>> GetAtividade([FromQuery] int limite = 10)
        {
            var id = IdLogado;
            limite = Math.Clamp(limite, 1, 50);

            var postagens = await _appDbContext.Postagens
                .Where(p => p.Topico!.LeituraAgendada!.Grupo!.Membros.Any(m => m.UsuarioId == id))
                .OrderByDescending(p => p.DataCriacao).ThenByDescending(p => p.Id)
                .Take(limite)
                .Select(p => new
                {
                    p.Id,
                    p.TopicoId,
                    TopicoTitulo = p.Topico!.Titulo,
                    LeituraId = p.Topico.LeituraAgendadaId,
                    LivroTitulo = p.Topico.LeituraAgendada!.Livro!.Titulo,
                    GrupoId = p.Topico.LeituraAgendada.GrupoId,
                    GrupoNome = p.Topico.LeituraAgendada.Grupo!.Nome,
                    AutorNomeUsuario = p.Autor!.NomeUsuario,
                    p.Conteudo,
                    p.Spoiler,
                    p.DataCriacao,
                    PrimeiraId = p.Topico.Postagens.OrderBy(x => x.DataCriacao).ThenBy(x => x.Id).Select(x => x.Id).First()
                })
                .ToListAsync();

            return Ok(postagens.Select(p => new AtividadeItem
            {
                PostagemId = p.Id,
                TopicoId = p.TopicoId,
                TopicoTitulo = p.TopicoTitulo,
                LeituraId = p.LeituraId,
                LivroTitulo = p.LivroTitulo,
                GrupoId = p.GrupoId,
                GrupoNome = p.GrupoNome,
                AutorNomeUsuario = p.AutorNomeUsuario,
                EhNovoTopico = p.Id == p.PrimeiraId,
                Spoiler = p.Spoiler,
                Trecho = p.Spoiler ? null : Resumir(p.Conteudo),
                DataCriacao = p.DataCriacao
            }));
        }

        // Começo do texto em uma linha, com "…" se for longo
        private static string Resumir(string texto)
        {
            var umaLinha = Regex.Replace(texto, @"\s+", " ").Trim();
            return umaLinha.Length <= 140 ? umaLinha : umaLinha[..140].TrimEnd() + "…";
        }
    }
}
