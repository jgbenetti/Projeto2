using System;

namespace Projeto2.Models
{
    // O que a API devolve sobre um usuário (sem SenhaHash)
    public class UsuarioPublico
    {
        public int Id { get; set; }
        public required string Nome { get; set; }
        public required string NomeUsuario { get; set; }
        public string? FotoPerfilUrl { get; set; }
        public string? Bio { get; set; }
        public string? GenerosFavoritos { get; set; }
        public DateTime DataCadastro { get; set; }

        public static UsuarioPublico De(Usuario u) => new UsuarioPublico
        {
            Id = u.Id,
            Nome = u.Nome,
            NomeUsuario = u.NomeUsuario,
            FotoPerfilUrl = u.FotoPerfilUrl,
            Bio = u.Bio,
            GenerosFavoritos = u.GenerosFavoritos,
            DataCadastro = u.DataCadastro
        };
    }
}
