using GestionTurnos.Dominio;
using Microsoft.EntityFrameworkCore;

namespace GestionTurnos.Infra;

public class GestionTurnosDbContext(DbContextOptions<GestionTurnosDbContext> options) : DbContext(options)
{
    public const string IndiceEmail = "ix_colaboradores_email";

    public DbSet<Colaborador> Colaboradores => Set<Colaborador>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Colaborador>(colaborador =>
        {
            colaborador.ToTable("colaboradores");
            colaborador.Property(c => c.Id).ValueGeneratedNever();
            colaborador.Property(c => c.Nombre);
            colaborador.Property(c => c.Email);
            colaborador.Property(c => c.Pais)
                .HasConversion(pais => pais.Codigo, codigo => Pais.Crear(codigo).Value)
                .HasMaxLength(2);
            colaborador.HasIndex(c => c.Email).IsUnique().HasDatabaseName(IndiceEmail);
        });
    }
}
