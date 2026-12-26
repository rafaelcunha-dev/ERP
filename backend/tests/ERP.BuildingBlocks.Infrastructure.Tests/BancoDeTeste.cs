using ERP.BuildingBlocks.Infrastructure.Tests;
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
