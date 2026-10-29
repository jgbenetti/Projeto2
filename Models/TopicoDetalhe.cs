using System;
using System.Collections.Generic;

namespace Projeto2.Models
{
    // Um tópico aberto, com todas as postagens e o que o usuário logado pode fazer
    public class TopicoDetalhe
    {
        public int Id { get; set; }
        public required string Titulo { get; set; }
        public DateTime DataCriacao { get; set; }
        public required string AutorNomeUsuario { get; set; }

        // Para a trilha "Grupo › Livro › Tópico"
        public int LeituraId { get; set; }
        public required string LivroTitulo { get; set; }
        public int GrupoId { get; set; }
        public required string GrupoNome { get; set; }

        public bool PodeResponder { get; set; }     // é membro do grupo
        public bool PodeApagarTopico { get; set; }  // autor do tópico ou admin

        public List<PostagemResumo> Postagens { get; set; } = new();
    }

    public class PostagemResumo
    {
        public int Id { get; set; }
        public required string Conteudo { get; set; }
        public bool Spoiler { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime? DataEdicao { get; set; }

        public int AutorId { get; set; }
        public required string AutorNome { get; set; }
        public string? AutorFotoUrl { get; set; }
        public required string AutorNomeUsuario { get; set; }
        public bool AutorAtivo { get; set; }

        public bool EhPrimeira { get; set; }        // mensagem inicial do tópico
        public bool PodeEditar { get; set; }        // só o autor
        public bool PodeExcluir { get; set; }       // autor ou admin (a inicial só sai apagando o tópico)
    }
}
