using ERP.BuildingBlocks.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.BuildingBlocks.Infrastructure.Tests;

/// <summary>DbContext só de teste, com uma entidade mínima, para comprovar o mecanismo antes do mapeamento do Cadastro de Pessoas.</summary>
public sealed class ContextoDeTeste(DbContextOptions<ContextoDeTeste> options, Guid? tenantId)
    : TenantDbContext(options, new EmpresaDeTeste(tenantId))
{
    public DbSet<RegistroDeTeste> Registros => Set<RegistroDeTeste>();

    protected override void ConfigureModel(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<RegistroDeTeste>(registro =>
        {
            registro.HasKey(r => r.Id);
            registro.Property(r => r.Id).ValueGeneratedNever(); // O Id é gerado no domínio (Entity).
        });

    /// <summary>Empresa fixa do contexto, no lugar da implementação da Api que lê o token (Etapa 05).</summary>
    private sealed record EmpresaDeTeste(Guid? TenantId) : ITenantContext;
}
