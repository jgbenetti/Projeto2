using System;

namespace Projeto2.Models
{
    // Uma postagem recente nos grupos do usuário (seção "Atividade recente")
    public class AtividadeItem
    {
        public int PostagemId { get; set; }
        public int TopicoId { get; set; }
        public required string TopicoTitulo { get; set; }
        public int LeituraId { get; set; }
        public required string LivroTitulo { get; set; }
        public int GrupoId { get; set; }
        public required string GrupoNome { get; set; }
        public required string AutorNomeUsuario { get; set; }
        public bool EhNovoTopico { get; set; }
        public bool Spoiler { get; set; }
        public string? Trecho { get; set; }         // começo do texto; null se for spoiler
        public DateTime DataCriacao { get; set; }
    }
}
