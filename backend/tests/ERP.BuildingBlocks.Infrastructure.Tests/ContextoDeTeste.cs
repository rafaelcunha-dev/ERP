using ERP.BuildingBlocks.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.BuildingBlocks.Infrastructure.Tests;

/// <summary>DbContext só de teste, com uma entidade mínima, para comprovar o mecanismo antes do mapeamento do Cadastro de Pessoas.</summary>
public sealed class ContextoDeTeste(DbContextOptions<ContextoDeTeste> options, Guid? tenantId)
    : TenantDbContext(options, new EmpresaDeTeste(tenantId))
{
    public DbSet<RegistroDeTeste> Registros => Set<RegistroDeTeste>();

    public DbSet<RegistroFilhoDeTeste> Filhos => Set<RegistroFilhoDeTeste>();

    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RegistroDeTeste>(registro =>
        {
            registro.HasKey(r => r.Id);
            registro.Property(r => r.Id).ValueGeneratedNever(); // O Id é gerado no domínio (Entity).

            // O TenantId é declarado aqui porque a chave alternativa o usa antes de o TenantDbContext aplicar os filtros.
            registro.Property<Guid>(TenantIdProperty);
            registro.HasAlternateKey(TenantIdProperty, nameof(RegistroDeTeste.Id)); // Alvo da FK composta (ADR 0003, seção 3.4).
            registro.Property(r => r.Codigo).HasConversion(c => c!.Valor, v => CodigoDeTeste.Criar(v));
        });

        modelBuilder.Entity<RegistroFilhoDeTeste>(filho =>
        {
            filho.HasKey(f => f.Id);
            filho.Property(f => f.Id).ValueGeneratedNever();

            filho.Property<Guid>(TenantIdProperty);
            filho.HasOne<RegistroDeTeste>()
                .WithMany()
                .HasForeignKey(TenantIdProperty, nameof(RegistroFilhoDeTeste.RegistroId))
                .HasPrincipalKey(TenantIdProperty, nameof(RegistroDeTeste.Id));
        });
    }

    /// <summary>Empresa fixa do contexto, no lugar da implementação da Api que lê o token (Etapa 05).</summary>
    private sealed record EmpresaDeTeste(Guid? TenantId) : ITenantContext;
}
