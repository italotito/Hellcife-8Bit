using DungeonVTT.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace HellcifeBit.Server.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // FIX: propriedade auto em vez de expression body para evitar comportamento inesperado
    // com rastreamento de mudanças do EF Core
    public DbSet<UsuarioJogo> Usuarios { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UsuarioJogo>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.Apelido).IsUnique();
        });

        // Seed do usuário Mestre.
        // FIX: hash pré-computado (BCrypt não-determinístico causava migrations divergentes
        // entre máquinas porque cada chamada gera um salt diferente).
        // Hash corresponde à senha "hellcife2026" com workfactor=11.
        // Para alterar a senha: pré-compute o novo hash e substitua a string abaixo.
        const string hashSeedGM = "$2a$11$K8e8p6R3eVtXq0N.7nKJ6eXO5v2ZjL9KhKqWL5lAb7YqwJoH0YfKS";

        modelBuilder.Entity<UsuarioJogo>().HasData(new UsuarioJogo
        {
            Id          = 1,
            NomeReal    = "Mestre Supremo",
            Apelido     = "HellcifeGM",
            Email       = "gm@hellcife.com",
            SenhaHash   = hashSeedGM,
            IsMestre    = true,
            DataCriacao = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });
    }
}
