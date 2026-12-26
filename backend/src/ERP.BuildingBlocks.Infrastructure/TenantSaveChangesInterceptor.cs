using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ERP.BuildingBlocks.Infrastructure;

/// <summary>Regras de empresa na gravação das entidades ITenantOwned (ADR 0003, seção 3.3). Não trata a exclusão lógica (ADR 0004).</summary>
internal sealed class TenantSaveChangesInterceptor : SaveChangesInterceptor
{
    private TenantSaveChangesInterceptor()
    {
    }

    /// <summary>Instância única: o interceptor não guarda estado, e uma instância nova por contexto faria o EF Core criar um provedor de serviços interno a cada vez.</summary>
    public static TenantSaveChangesInterceptor Instance { get; } = new();

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ApplyTenantRules(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        ApplyTenantRules(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private static void ApplyTenantRules(DbContext? dbContext)
    {
        if (dbContext is not TenantDbContext context)
        {
            throw new InvalidOperationException("O interceptor de empresa só atende DbContexts derivados de TenantDbContext.");
        }

        foreach (var entry in context.ChangeTracker.Entries<ITenantOwned>().ToList())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }

            var tenantId = context.CurrentTenantId; // Sem empresa: exceção, e nada é gravado.
            var property = entry.Property<Guid>(TenantDbContext.TenantIdProperty);

            if (entry.State == EntityState.Added)
            {
                property.CurrentValue = tenantId;
            }
            else if (property.OriginalValue != tenantId)
            {
                throw new InvalidOperationException("Alteração ou exclusão de um registro de outra empresa.");
            }
            else if (property.CurrentValue != tenantId)
            {
                throw new InvalidOperationException("Tentativa de mudar a empresa de um registro.");
            }
        }
    }
}
