using ERP.BuildingBlocks.Application;
using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Persistence;

/// <summary>DbContext do Cadastro de Pessoas (schema pessoas): o isolamento por empresa e a exclusão lógica vêm do TenantDbContext.</summary>
internal sealed class PessoasDbContext(DbContextOptions<PessoasDbContext> options, ITenantContext tenantContext)
    : TenantDbContext(options, tenantContext)
{
    public const string Schema = "pessoas";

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
}
