namespace Projeto2.Models
{
    // Um grupo na página de perfil de alguém
    public class GrupoDoUsuario
    {
        public int Id { get; set; }
        public required string Nome { get; set; }
        public bool Privado { get; set; }
        public PapelGrupo Papel { get; set; }   // papel da pessoa do perfil nesse grupo
    }
}
