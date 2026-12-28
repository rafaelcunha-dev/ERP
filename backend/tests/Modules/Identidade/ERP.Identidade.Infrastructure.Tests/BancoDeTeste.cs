using System.Security.Cryptography;
using ERP.Identidade.Infrastructure.Persistence;
using ERP.Identidade.Infrastructure.Tests;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

[assembly: AssemblyFixture(typeof(BancoDeTeste))]

namespace ERP.Identidade.Infrastructure.Tests;

/// <summary>
/// Banco LocalDB dos testes de integração da Identidade (D10 da atividade 5.5, como a D1 da Etapa 04): criado pela migration do
/// IdentidadeDbContext no início da execução e removido no fim (CA-E05-05). Cada teste usa dados novos, sem limpeza entre testes.
/// </summary>
public sealed class BancoDeTeste : IAsyncLifetime
{
    private const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=ERP_Identidade_Infrastructure_Tests;Integrated Security=true;TrustServerCertificate=true";

    // Todo aviso do EF Core vira exceção: um aviso novo no modelo, na criação do banco ou numa consulta faz o teste falhar.
    private readonly DbContextOptions<IdentidadeDbContext> _options =
        new DbContextOptionsBuilder<IdentidadeDbContext>()
            .UseSqlServer(ConnectionString, IdentidadeDbContext.ConfigureSqlServer)
            .ConfigureWarnings(avisos => avisos.Default(WarningBehavior.Throw))
            .Options;

    /// <summary>Contexto novo, sem empresa: a Identidade fica fora do isolamento (ADR 0005, seção 2).</summary>
    /// <remarks>internal: o IdentidadeDbContext é internal, e a classe precisa ser pública para a fixture do xUnit.</remarks>
    internal IdentidadeDbContext CriarContexto() => new(_options);

    /// <summary>CNPJ novo, só com dígitos: o CNPJ é único no sistema (RN-ID-01), e cada teste usa os seus.</summary>
    public static string NovoCnpj() => RandomNumberGenerator.GetString("0123456789", 14);

    /// <summary>E-mail novo: o e-mail é único no sistema (RN-ID-05), e cada teste usa os seus.</summary>
    public static string NovoEmail() => $"{Guid.CreateVersion7():N}@teste.com";

    public async ValueTask InitializeAsync()
    {
        await using var contexto = CriarContexto();
        await contexto.Database.EnsureDeletedAsync(); // Resto de uma execução interrompida.
        await contexto.Database.MigrateAsync(); // Recusa um modelo com mudanças fora das migrations.
    }

    public async ValueTask DisposeAsync()
    {
        await using var contexto = CriarContexto();
        await contexto.Database.EnsureDeletedAsync();
    }
}
