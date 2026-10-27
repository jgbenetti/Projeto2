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
using BC = BCrypt.Net.BCrypt;

namespace Projeto2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsuarioController : ControllerBase
    {
        private readonly AppDbContext _appDbContext;

        public UsuarioController(AppDbContext appDbContext)
        {
            _appDbContext = appDbContext;
        }

        // Id do usuário logado, lido do JWT
        private int IdLogado => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        // [HttpPost]
        // public async Task<IActionResult> AddUsuario([FromBody] Usuario usuario)
        // {
        //     if (!ModelState.IsValid)
        //     {
        //         return BadRequest(ModelState);
        //     }
        //     _appDbContext.UserData.Add(usuario);
        //     await _appDbContext.SaveChangesAsync();

        //     return Created("Usuario criado com sucesso!", usuario);
        // }

        [HttpPost]
        public async Task<IActionResult> AddUsuario([FromBody] Cadastro dados)
        {
            if (await _appDbContext.UserData.AnyAsync(u => u.Email == dados.Email))
                return Conflict(new { error = "Email já está em uso." });

            if (await _appDbContext.UserData.AnyAsync(u => u.NomeUsuario == dados.NomeUsuario))
                return Conflict(new { error = "Nome de usuário já está em uso." });

            var user = new Usuario {
                Nome = dados.Nome,
                NomeUsuario = dados.NomeUsuario,
                Email = dados.Email,
                SenhaHash = BC.HashPassword(dados.Senha)
            };

            await _appDbContext.UserData.AddAsync(user);
            await _appDbContext.SaveChangesAsync();

            return CreatedAtAction(nameof(GetUsuarioById), new { id = user.Id }, UsuarioPublico.De(user));
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<UsuarioPublico>>> GetUsuarios()
        {
            var usuarios = await _appDbContext.UserData
                .Where(u => u.Ativo)
                .ToListAsync();
            return Ok(usuarios.Select(UsuarioPublico.De));
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<UsuarioPublico>> GetUsuarioById(int id)
        {
            var usuario = await _appDbContext.UserData.FindAsync(id);
            if (usuario == null || !usuario.Ativo)
            {
                return NotFound("Usuário não encontrado!");
            }
            return Ok(UsuarioPublico.De(usuario));
        }

        [Authorize]
        [HttpPut("{id}")]
        public async Task<ActionResult<UsuarioPublico>> UpdateUsuario(int id, [FromBody] AtualizarUsuario dados)
        {
            if (id != IdLogado)
                return Forbid();

            var usuarioExistente = await _appDbContext.UserData.FindAsync(id);
            if (usuarioExistente == null || !usuarioExistente.Ativo)
            {
                return NotFound("Usuário não encontrado!");
            }

            if (await _appDbContext.UserData.AnyAsync(u => u.NomeUsuario == dados.NomeUsuario && u.Id != id))
                return Conflict(new { error = "Nome de usuário já está em uso." });

            // Só os campos editáveis; Id, Email, SenhaHash, DataCadastro e Ativo não mudam aqui
            usuarioExistente.Nome = dados.Nome;
            usuarioExistente.NomeUsuario = dados.NomeUsuario;
            usuarioExistente.FotoPerfilUrl = dados.FotoPerfilUrl;
            usuarioExistente.Bio = dados.Bio;
            usuarioExistente.GenerosFavoritos = dados.GenerosFavoritos;

            await _appDbContext.SaveChangesAsync();

            return Ok(UsuarioPublico.De(usuarioExistente));
        }

        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUsuario(int id)
        {
            if (id != IdLogado)
                return Forbid();

            var usuario = await _appDbContext.UserData.FindAsync(id);
            if (usuario == null || !usuario.Ativo)
            {
                return NotFound("Usuário não encontrado!");
            }

            // Quem criou grupos ou escreveu no fórum é só desativado, para não apagar o conteúdo
            bool temConteudo =
                await _appDbContext.Grupos.AnyAsync(g => g.CriadorId == id) ||
                await _appDbContext.Topicos.AnyAsync(t => t.AutorId == id) ||
                await _appDbContext.Postagens.AnyAsync(p => p.AutorId == id);

            if (temConteudo)
                usuario.Ativo = false;
            else
                _appDbContext.UserData.Remove(usuario);

            await _appDbContext.SaveChangesAsync();

            return Ok("Usuário deletado com sucesso!");
        }
    }
}
