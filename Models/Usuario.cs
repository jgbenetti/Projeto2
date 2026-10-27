using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace Projeto2.Models
{
    public class Usuario
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "O nome é obrigatório.")]
        [MaxLength(100)]
        public required string Nome { get; set; }

        [Required(ErrorMessage = "O nome de usuário é obrigatório.")]
        [MaxLength(30)]
        public required string NomeUsuario { get; set; }

        [Required(ErrorMessage = "O email é obrigatório.")]
        [EmailAddress(ErrorMessage = "Email inválido.")]
        [MaxLength(255)]
        public required string Email { get; set; }

        // Nunca guardar a senha em texto puro: use BCrypt.Net.BCrypt.HashPassword(senha)
        [Required]
        public required string SenhaHash { get; set; }

        public bool EmailConfirmado { get; set; } = false;

        [MaxLength(500)]
        public string? FotoPerfilUrl { get; set; }

        [MaxLength(500)]
        public string? Bio { get; set; }

        [MaxLength(200)]
        public string? GenerosFavoritos { get; set; }

        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;

        public DateTime? UltimoAcesso { get; set; }

        // Desativar em vez de excluir, para não quebrar postagens antigas
        public bool Ativo { get; set; } = true;

        public ICollection<MembroGrupo> Grupos { get; set; } = new List<MembroGrupo>();
    }
}
