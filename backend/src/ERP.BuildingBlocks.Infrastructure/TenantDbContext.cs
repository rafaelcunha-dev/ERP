using System.Linq.Expressions;
using ERP.BuildingBlocks.Application;
using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace ERP.BuildingBlocks.Infrastructure;

/// <summary>Base dos DbContexts dos módulos: aplica os filtros nomeados de empresa e de exclusão (ADR 0003, seção 3.2; ADR 0004) e registra o interceptor de gravação (ADR 0003, seção 3.3).</summary>
public abstract class TenantDbContext(DbContextOptions options, ITenantContext tenantContext) : DbContext(options)
{
    /// <summary>Nome do filtro de empresa, que nunca é desligado (ADR 0003, seção 3.5).</summary>
    public const string TenantFilter = "Tenant";

    /// <summary>Nome do filtro de exclusão lógica, o único que uma consulta pode desligar.</summary>
    public const string SoftDeleteFilter = "SoftDelete";

    /// <summary>Shadow property da empresa nas entidades ITenantOwned (ADR 0003, seção 3.1).</summary>
    public const string TenantIdProperty = "TenantId";

    /// <summary>Empresa da operação atual, lida a cada consulta e a cada gravação. Sem empresa (null ou Guid.Empty), lança exceção.</summary>
    internal Guid CurrentTenantId =>
        tenantContext.TenantId is { } tenantId && tenantId != Guid.Empty
            ? tenantId
            : throw new InvalidOperationException("Operação sem empresa no contexto.");

    /// <summary>Mapeamento do módulo. Os filtros são aplicados depois, a toda entidade marcada.</summary>
    protected abstract void ConfigureModel(ModelBuilder modelBuilder);

    protected sealed override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureModel(modelBuilder);
        ApplyIsolationFilters(modelBuilder);
    }

    protected sealed override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.AddInterceptors(TenantSaveChangesInterceptor.Instance);

    private void ApplyIsolationFilters(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes().Where(t => t.BaseType is null).ToList())
        {
            var clrType = entityType.ClrType;
            if (!typeof(ITenantOwned).IsAssignableFrom(clrType) && !typeof(ISoftDeletable).IsAssignableFrom(clrType))
            {
                // Um tipo sem marca não é configurado aqui: Entity() o tornaria explícito, e um tipo que o módulo
                // mapeou como coluna (por exemplo, com conversor) deixaria de ser descartado pelo EF Core.
                continue;
            }

            var entity = Expression.Parameter(clrType, "entity");
            var builder = modelBuilder.Entity(clrType);

            if (typeof(ITenantOwned).IsAssignableFrom(clrType))
            {
                builder.Property<Guid>(TenantIdProperty).IsRequired();

                // entity => EF.Property<Guid>(entity, "TenantId") == this.CurrentTenantId. O DbContext entra como
                // constante, como num lambda escrito no OnModelCreating, e o EF Core a troca pelo contexto de cada consulta.
                var tenantId = Expression.Call(typeof(EF), nameof(EF.Property), [typeof(Guid)], entity, Expression.Constant(TenantIdProperty));
                var currentTenantId = Expression.Property(Expression.Constant(this, typeof(TenantDbContext)), nameof(CurrentTenantId));
                builder.HasQueryFilter(TenantFilter, Expression.Lambda(Expression.Equal(tenantId, currentTenantId), entity));
            }

            if (typeof(ISoftDeletable).IsAssignableFrom(clrType))
            {
                // entity => !entity.Excluida
                var excluida = Expression.Property(entity, typeof(ISoftDeletable).GetProperty(nameof(ISoftDeletable.Excluida))!);
                builder.HasQueryFilter(SoftDeleteFilter, Expression.Lambda(Expression.Not(excluida), entity));
            }
        }
    }
}
