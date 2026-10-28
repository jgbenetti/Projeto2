using System;
using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    // Admin muda as datas de uma leitura (o livro não muda; para trocar, cancele e agende outra)
    public class AtualizarLeitura
    {
        [Required(ErrorMessage = "A data de início é obrigatória.")]
        public DateOnly? DataInicio { get; set; }

        [Required(ErrorMessage = "A data de fim é obrigatória.")]
        public DateOnly? DataFim { get; set; }
    }
}
