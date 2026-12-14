using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace GestionTurnos.Infra;

public class GestionTurnosDbContext(DbContextOptions<GestionTurnosDbContext> options) : DbContext(options)
{
    public const string IndiceEmail = "ix_colaboradores_email";

    public DbSet<Colaborador> Colaboradores => Set<Colaborador>();
    public DbSet<Turno> Turnos => Set<Turno>();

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

        // La restricción de exclusión usa btree_gist; EF no la declara y va como SQL en la migración
        modelBuilder.HasPostgresExtension("btree_gist");
        modelBuilder.Entity<Turno>(turno =>
        {
            turno.ToTable("turnos");
            turno.Property(t => t.Id).ValueGeneratedNever();
            // Hora local, sin zona (ADR 000010)
            turno.Property(t => t.Inicio).HasColumnType("timestamp without time zone");
            turno.Property(t => t.Fin).HasColumnType("timestamp without time zone");
            // Sin cascada: no se borra un colaborador con turnos (ADR 000012)
            turno.HasOne<Colaborador>().WithMany()
                .HasForeignKey(t => t.ColaboradorId)
                .OnDelete(DeleteBehavior.NoAction);
            turno.HasIndex(t => new { t.ColaboradorId, t.Inicio });
        });
    }
}
