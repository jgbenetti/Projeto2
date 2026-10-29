using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    // Corpo do pedido para entrar num grupo privado
    public class PedirEntrada
    {
        [MaxLength(300, ErrorMessage = "A mensagem pode ter no máximo 300 caracteres.")]
        public string? Mensagem { get; set; }
    }
}
