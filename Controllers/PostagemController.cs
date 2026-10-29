using System;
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
    public class PostagemController : BaseController
    {
        public PostagemController(AppDbContext appDbContext) : base(appDbContext)
        {
        }

        private Task<Postagem?> CarregarPostagem(int id) =>
            _appDbContext.Postagens
                .Include(p => p.Topico).ThenInclude(t => t!.LeituraAgendada).ThenInclude(l => l!.Grupo)
                .FirstOrDefaultAsync(p => p.Id == id);

        // Edita o texto (só o autor); marca a data da edição
        [HttpPut("{id}")]
        public async Task<IActionResult> Editar(int id, [FromBody] EscreverPostagem dados)
        {
            var postagem = await CarregarPostagem(id);
            var grupo = postagem?.Topico!.LeituraAgendada!.Grupo;

            if (postagem == null || !PodeVer(grupo!, await MeuPapel(grupo!.Id)))
                return NotFound("Postagem não encontrada!");
            if (postagem.AutorId != IdLogado)
                return Forbid();

            if (string.IsNullOrWhiteSpace(dados.Conteudo))
                return BadRequest(new { error = "A mensagem não pode ficar em branco." });

            postagem.Conteudo = dados.Conteudo.Trim();
            postagem.Spoiler = dados.Spoiler;
            postagem.DataEdicao = DateTime.UtcNow;
            await _appDbContext.SaveChangesAsync();

            return Ok(new { success = true });
        }

        // Apaga uma resposta (autor, moderador ou admin). A mensagem inicial só sai apagando o tópico
        [HttpDelete("{id}")]
        public async Task<IActionResult> Apagar(int id)
        {
            var postagem = await CarregarPostagem(id);
            var grupo = postagem?.Topico!.LeituraAgendada!.Grupo;
            var papel = grupo == null ? null : await MeuPapel(grupo.Id);

            if (postagem == null || !PodeVer(grupo!, papel))
                return NotFound("Postagem não encontrada!");
            if (postagem.AutorId != IdLogado && !PodeModerar(papel))
                return Forbid();

            int primeiraId = await _appDbContext.Postagens
                .Where(p => p.TopicoId == postagem.TopicoId)
                .OrderBy(p => p.DataCriacao).ThenBy(p => p.Id)
                .Select(p => p.Id)
                .FirstAsync();

            if (postagem.Id == primeiraId)
                return BadRequest(new { error = "Esta é a mensagem inicial do tópico. Para removê-la, apague o tópico." });

            _appDbContext.Postagens.Remove(postagem);
            await _appDbContext.SaveChangesAsync();

            return Ok(new { success = true });
        }
    }
}
