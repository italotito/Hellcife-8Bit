using DungeonVTT.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace HellcifeBit.Server.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<UsuarioJogo> Usuarios => Set<UsuarioJogo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UsuarioJogo>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.Apelido).IsUnique();
        });

        // Seed Mestre user
        modelBuilder.Entity<UsuarioJogo>().HasData(new UsuarioJogo
        {
            Id = 1,
            NomeReal = "Mestre Supremo",
            Apelido = "HellcifeGM",
            Email = "gm@hellcife.com",
            SenhaHash = BCrypt.Net.BCrypt.HashPassword("hellcife2026"),
            IsMestre = true,
            DataCriacao = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });
    }
}
