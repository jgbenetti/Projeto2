using System.ComponentModel.DataAnnotations;

namespace Projeto2.Models
{
    // Admin promove um membro a moderador ou volta a membro comum
    public class AlterarPapel
    {
        [Required(ErrorMessage = "Informe o papel.")]
        public PapelGrupo? Papel { get; set; }
    }
}
