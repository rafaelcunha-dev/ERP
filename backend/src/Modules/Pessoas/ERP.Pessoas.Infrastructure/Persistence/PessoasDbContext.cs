using ERP.BuildingBlocks.Application;
using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ERP.Pessoas.Infrastructure.Persistence;

/// <summary>DbContext do Cadastro de Pessoas (schema pessoas): o isolamento por empresa e a exclusão lógica vêm do TenantDbContext.</summary>
internal sealed class PessoasDbContext(DbContextOptions<PessoasDbContext> options, ITenantContext tenantContext)
    : TenantDbContext(options, tenantContext)
{
    public const string Schema = "pessoas";

    /// <summary>
    /// Opções do SQL Server que toda criação do contexto usa: o histórico das migrations fica no schema do módulo
    /// (D6 da atividade 4.6), pois o padrão do EF é o dbo mesmo com o HasDefaultSchema.
    /// </summary>
    public static void ConfigureSqlServer(SqlServerDbContextOptionsBuilder sqlServer) =>
        sqlServer.MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schema);

    /// <summary>Raiz do agregado: papéis, endereços e contatos são lidos e gravados pela Pessoa.</summary>
    public DbSet<Pessoa> Pessoas => Set<Pessoa>();

    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfiguration(new PessoaConfiguration());
        modelBuilder.ApplyConfiguration(new ClienteConfiguration());
        modelBuilder.ApplyConfiguration(new FornecedorConfiguration());
        modelBuilder.ApplyConfiguration(new VendedorConfiguration());
        modelBuilder.ApplyConfiguration(new TransportadoraConfiguration());
        modelBuilder.ApplyConfiguration(new ColaboradorConfiguration());
        modelBuilder.ApplyConfiguration(new EnderecoConfiguration());
        modelBuilder.ApplyConfiguration(new ContatoConfiguration());
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAggregateRules();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ApplyAggregateRules();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>Regras de gravação do agregado (D5 e D6 da Etapa 04), antes do interceptor de empresa, que roda dentro do base.</summary>
    private void ApplyAggregateRules()
    {
        ChangeTracker.DetectChanges();
        CopyExclusionToVendedores();
        MarkPessoasWithChangedParts();
    }

    // D6: a cópia da marca de exclusão acompanha a pessoa, para o índice único do código de vendedor (RN-18).
    private void CopyExclusionToVendedores()
    {
        foreach (EntityEntry<Pessoa> pessoa in ChangeTracker.Entries<Pessoa>().ToList())
        {
            if (pessoa.State != EntityState.Modified || !pessoa.Property(p => p.Excluida).IsModified)
            {
                continue;
            }

            if (!pessoa.Reference(p => p.Vendedor).IsLoaded)
            {
                throw new InvalidOperationException("Exclusão ou restauração de uma pessoa sem o papel Vendedor carregado.");
            }

            if (pessoa.Entity.Vendedor is { } vendedor)
            {
                Entry(vendedor).Property<bool>(VendedorConfiguration.PessoaExcluidaProperty).CurrentValue = pessoa.Entity.Excluida;
            }
        }
    }

    // D5: qualquer parte alterada muda a versão da pessoa, para o conflito de edição (RNF-03).
    private void MarkPessoasWithChangedParts()
    {
        List<Guid> pessoaIds = [.. ChangeTracker.Entries()
            .Where(parte => parte.Entity is Papel or Endereco or Contato
                && parte.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(parte => (Guid)parte.Property(PessoaConfiguration.PessoaIdProperty).CurrentValue!)
            .Distinct()];

        foreach (Guid pessoaId in pessoaIds)
        {
            EntityEntry<Pessoa> pessoa = ChangeTracker.Entries<Pessoa>().SingleOrDefault(p => p.Entity.Id == pessoaId)
                ?? throw new InvalidOperationException("Parte do agregado gravada sem a pessoa carregada.");

            if (pessoa.State == EntityState.Unchanged)
            {
                pessoa.State = EntityState.Modified;
            }
        }
    }
}
