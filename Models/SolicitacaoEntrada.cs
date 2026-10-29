using System;
using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    // Pedido de um usuário para entrar num grupo privado; o admin aceita ou recusa
    public class SolicitacaoEntrada
    {
        [Key]
        public int Id { get; set; }

        public int GrupoId { get; set; }
        public Grupo? Grupo { get; set; }

        public int UsuarioId { get; set; }
        public Usuario? Usuario { get; set; }

        // Mensagem opcional para o admin (ex.: "Oi! Sou da turma de Letras")
        [MaxLength(300)]
        public string? Mensagem { get; set; }

        public DateTime DataSolicitacao { get; set; } = DateTime.UtcNow;
    }
}
