using ERP.BuildingBlocks.Application;
using ERP.Pessoas.Infrastructure.Persistence;
using ERP.Pessoas.Infrastructure.Tests;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

[assembly: AssemblyFixture(typeof(BancoDeTeste))]

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>
/// Banco LocalDB dos testes de integração do Cadastro de Pessoas (D1 da Etapa 04): criado pelas migrations do
/// PessoasDbContext no início da execução e removido no fim (CA-E04-12). Cada teste usa empresas novas, sem limpeza
/// entre testes.
/// </summary>
public sealed class BancoDeTeste : IAsyncLifetime
{
    private const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=ERP_Pessoas_Infrastructure_Tests;Integrated Security=true;TrustServerCertificate=true";

    // Todo aviso do EF Core vira exceção: um aviso novo no modelo, na criação do banco ou numa consulta faz o teste falhar.
    private readonly DbContextOptions<PessoasDbContext> _options =
        new DbContextOptionsBuilder<PessoasDbContext>()
            .UseSqlServer(ConnectionString, PessoasDbContext.ConfigureSqlServer)
            .ConfigureWarnings(avisos => avisos.Default(WarningBehavior.Throw))
            .Options;

    /// <summary>Contexto da empresa informada; null simula a operação sem empresa.</summary>
    /// <remarks>internal: o PessoasDbContext é internal, e a classe precisa ser pública para a fixture do xUnit.</remarks>
    internal PessoasDbContext CriarContexto(Guid? tenantId) => new(_options, new Empresa(tenantId));

    /// <summary>Empresa nova: cada teste usa as suas, sem limpeza entre testes.</summary>
    public static Guid NovaEmpresa() => Guid.CreateVersion7();

    public async ValueTask InitializeAsync()
    {
        await using var contexto = CriarContexto(null);
        await contexto.Database.EnsureDeletedAsync(); // Resto de uma execução interrompida.
        await contexto.Database.MigrateAsync(); // Recusa um modelo com mudanças fora das migrations.
    }

    public async ValueTask DisposeAsync()
    {
        await using var contexto = CriarContexto(null);
        await contexto.Database.EnsureDeletedAsync();
    }

    /// <summary>Empresa fixa do contexto: a resolução pelo token é da Etapa 05.</summary>
    private sealed record Empresa(Guid? TenantId) : ITenantContext;
}
