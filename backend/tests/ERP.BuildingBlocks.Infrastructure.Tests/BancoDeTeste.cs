using ERP.BuildingBlocks.Infrastructure.Tests;
using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;

[assembly: AssemblyFixture(typeof(BancoDeTeste))]

namespace ERP.BuildingBlocks.Infrastructure.Tests;

/// <summary>
/// Banco LocalDB dos testes de integração (D1 da Etapa 04): criado a partir do modelo no início da execução e removido
/// no fim. Cada teste usa empresas novas, sem limpeza entre testes.
/// </summary>
public sealed class BancoDeTeste : IAsyncLifetime
{
    private const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=ERP_BuildingBlocks_Infrastructure_Tests;Integrated Security=true;TrustServerCertificate=true";

    private readonly DbContextOptions<ContextoDeTeste> _options =
        new DbContextOptionsBuilder<ContextoDeTeste>().UseSqlServer(ConnectionString).Options;

    /// <summary>Contexto da empresa informada; null simula a operação sem empresa.</summary>
    public ContextoDeTeste CriarContexto(Guid? tenantId) => new(_options, tenantId);

    /// <summary>Duas empresas novas: cada teste usa as suas, sem limpeza entre testes.</summary>
    public static (Guid EmpresaA, Guid EmpresaB) NovasEmpresas() => (Guid.CreateVersion7(), Guid.CreateVersion7());

    /// <summary>Grava a entidade pelo SaveChanges no contexto da empresa, com o interceptor preenchendo o TenantId.</summary>
    public async Task<T> GravarAsync<T>(Guid empresa, T entidade)
        where T : Entity
    {
        await using var contexto = CriarContexto(empresa);
        contexto.Add(entidade);
        await contexto.SaveChangesAsync(TestContext.Current.CancellationToken);
        return entidade;
    }

    public async ValueTask InitializeAsync()
    {
        await using var contexto = CriarContexto(null);
        await contexto.Database.EnsureDeletedAsync(); // Resto de uma execução interrompida.
        await contexto.Database.EnsureCreatedAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await using var contexto = CriarContexto(null);
        await contexto.Database.EnsureDeletedAsync();
    }
}
