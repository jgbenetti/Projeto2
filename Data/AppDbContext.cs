using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Projeto2.Models;

namespace Projeto2.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Usuario> UserData { get; set; }
        public DbSet<Grupo> Grupos { get; set; }
        public DbSet<MembroGrupo> MembrosGrupo { get; set; }
        public DbSet<Livro> Livros { get; set; }
        public DbSet<LeituraAgendada> LeiturasAgendadas { get; set; }
        public DbSet<Topico> Topicos { get; set; }
        public DbSet<Postagem> Postagens { get; set; }
        public DbSet<SolicitacaoEntrada> SolicitacoesEntrada { get; set; }

        // Todas as datas são gravadas em UTC; ao ler do MySQL, marca como UTC de novo
        // (sem isso o JSON sai sem o "Z" e o navegador acha que é horário local)
        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
            configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Email e nome de usuário não podem se repetir
            modelBuilder.Entity<Usuario>().HasIndex(u => u.Email).IsUnique();
            modelBuilder.Entity<Usuario>().HasIndex(u => u.NomeUsuario).IsUnique();

            modelBuilder.Entity<Livro>().HasIndex(l => l.Isbn).IsUnique();

            // Excluir um usuário não apaga os grupos e postagens dele (use Ativo = false)
            modelBuilder.Entity<Grupo>()
                .HasOne(g => g.Criador)
                .WithMany()
                .HasForeignKey(g => g.CriadorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MembroGrupo>()
                .HasKey(m => new { m.UsuarioId, m.GrupoId });

            // Só uma solicitação pendente por pessoa em cada grupo; somem junto com o grupo ou o usuário
            modelBuilder.Entity<SolicitacaoEntrada>()
                .HasIndex(s => new { s.GrupoId, s.UsuarioId }).IsUnique();

            modelBuilder.Entity<SolicitacaoEntrada>()
                .HasOne(s => s.Grupo)
                .WithMany(g => g.Solicitacoes)
                .HasForeignKey(s => s.GrupoId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SolicitacaoEntrada>()
                .HasOne(s => s.Usuario)
                .WithMany()
                .HasForeignKey(s => s.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MembroGrupo>()
                .HasOne(m => m.Usuario)
                .WithMany(u => u.Grupos)
                .HasForeignKey(m => m.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MembroGrupo>()
                .HasOne(m => m.Grupo)
                .WithMany(g => g.Membros)
                .HasForeignKey(m => m.GrupoId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LeituraAgendada>()
                .HasOne(l => l.Grupo)
                .WithMany(g => g.Leituras)
                .HasForeignKey(l => l.GrupoId)
                .OnDelete(DeleteBehavior.Cascade);

            // Não deixa excluir um livro que está em alguma leitura agendada
            modelBuilder.Entity<LeituraAgendada>()
                .HasOne(l => l.Livro)
                .WithMany(l => l.Leituras)
                .HasForeignKey(l => l.LivroId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Topico>()
                .HasOne(t => t.LeituraAgendada)
                .WithMany(l => l.Topicos)
                .HasForeignKey(t => t.LeituraAgendadaId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Topico>()
                .HasOne(t => t.Autor)
                .WithMany()
                .HasForeignKey(t => t.AutorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Postagem>()
                .HasOne(p => p.Topico)
                .WithMany(t => t.Postagens)
                .HasForeignKey(p => p.TopicoId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Postagem>()
                .HasOne(p => p.Autor)
                .WithMany()
                .HasForeignKey(p => p.AutorId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcDateTimeConverter() : base(
            v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
        {
        }
    }
}
