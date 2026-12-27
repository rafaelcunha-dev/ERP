using ERP.Pessoas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Banco dos testes criado pelas migrations (CA-E04-12), com o histórico no schema do módulo (D6 da atividade 4.6).</summary>
public class MigracoesTests(BancoDeTeste banco)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Todas_as_migrations_estao_aplicadas_no_banco_dos_testes()
    {
        await using var contexto = banco.CriarContexto(null);

        Assert.Empty(await contexto.Database.GetPendingMigrationsAsync(Cancelamento));
        Assert.Equal(contexto.Database.GetMigrations(), await contexto.Database.GetAppliedMigrationsAsync(Cancelamento));
    }

    // SQL só de leitura no catálogo do SQL Server, sem entidade com empresa: a tabela de histórico não está no modelo.
    [Fact]
    public async Task O_historico_das_migrations_fica_so_no_schema_pessoas()
    {
        await using var contexto = banco.CriarContexto(null);

        List<string> schemas = await contexto.Database
            .SqlQuery<string>($"""
                SELECT s.name AS Value
                FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id
                WHERE t.name = {HistoryRepository.DefaultTableName}
                """)
            .ToListAsync(Cancelamento);

        Assert.Equal(PessoasDbContext.Schema, Assert.Single(schemas));
    }
}
