using ERP.Identidade.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ERP.Identidade.Infrastructure.Tests;

/// <summary>
/// Banco dos testes criado pela migration da Identidade, conferido no catálogo do SQL Server (CA-E05-05), com o histórico das
/// migrations no schema identidade (CA-E05-03). A tabela das sessões guarda os hashes dos tokens de renovação (D9 da atividade 5.5).
/// </summary>
/// <remarks>SQL só de leitura no catálogo, sem entidade com empresa; os valores vão como parâmetros.</remarks>
public class MigracoesTests(BancoDeTeste banco)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Todas_as_migrations_estao_aplicadas_no_banco_dos_testes()
    {
        await using var contexto = banco.CriarContexto();

        Assert.Empty(await contexto.Database.GetPendingMigrationsAsync(Cancelamento));
        Assert.Equal(contexto.Database.GetMigrations(), await contexto.Database.GetAppliedMigrationsAsync(Cancelamento));
    }

    [Fact]
    public async Task O_historico_das_migrations_fica_so_no_schema_identidade()
    {
        List<string> schemas = await ConsultarAsync($"""
            SELECT s.name AS Value
            FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id
            WHERE t.name = {HistoryRepository.DefaultTableName}
            """);

        Assert.Equal(IdentidadeDbContext.Schema, Assert.Single(schemas));
    }

    [Fact]
    public async Task O_schema_identidade_tem_as_tabelas_da_empresa_do_usuario_e_da_sessao()
    {
        List<string> tabelas = await ConsultarAsync($"""
            SELECT t.name AS Value
            FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id
            WHERE s.name = {IdentidadeDbContext.Schema} AND t.name <> {HistoryRepository.DefaultTableName}
            """);

        Assert.Equal(["Empresas", "Sessoes", "Usuarios"], tabelas.Order());
    }

    [Fact]
    public async Task Cada_tabela_tem_o_Id_como_chave_primaria_clusterizada()
    {
        List<string> chaves = await ConsultarAsync($"""
            SELECT CONCAT(t.name, '.', c.name, ' ', i.type_desc COLLATE DATABASE_DEFAULT) AS Value
            FROM sys.indexes i
            JOIN sys.tables t ON t.object_id = i.object_id
            JOIN sys.schemas s ON s.schema_id = t.schema_id
            JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE s.name = {IdentidadeDbContext.Schema} AND i.is_primary_key = 1
                AND t.name <> {HistoryRepository.DefaultTableName}
            """);

        Assert.Equal(["Empresas.Id CLUSTERED", "Sessoes.Id CLUSTERED", "Usuarios.Id CLUSTERED"], chaves.Order());
    }

    [Fact]
    public async Task As_FKs_ligam_o_usuario_a_empresa_e_a_sessao_ao_usuario_sem_cascata()
    {
        List<string> fks = await ConsultarAsync($"""
            SELECT CONCAT(OBJECT_NAME(fk.parent_object_id), '.', c.name, ' -> ', OBJECT_NAME(fk.referenced_object_id), ' ',
                fk.delete_referential_action_desc COLLATE DATABASE_DEFAULT) AS Value
            FROM sys.foreign_keys fk
            JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
            JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
            WHERE SCHEMA_NAME(fk.schema_id) = {IdentidadeDbContext.Schema}
            """);

        Assert.Equal(["Sessoes.UsuarioId -> Usuarios NO_ACTION", "Usuarios.EmpresaId -> Empresas NO_ACTION"], fks.Order());
    }

    [Fact]
    public async Task Os_indices_unicos_sao_o_CNPJ_o_e_mail_e_o_hash_do_token_vigente()
    {
        List<string> indices = await ConsultarAsync($"""
            SELECT CONCAT(t.name, '.', c.name, CASE WHEN i.has_filter = 1 THEN ' com filtro' ELSE '' END) AS Value
            FROM sys.indexes i
            JOIN sys.tables t ON t.object_id = i.object_id
            JOIN sys.schemas s ON s.schema_id = t.schema_id
            JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE s.name = {IdentidadeDbContext.Schema} AND i.is_unique = 1 AND i.is_primary_key = 0
            """);

        Assert.Equal(["Empresas.Cnpj", "Sessoes.HashDoTokenVigente", "Usuarios.Email"], indices.Order());
    }

    [Fact]
    public async Task O_e_mail_usa_a_collation_sem_diferenca_de_caixa()
    {
        List<string> collations = await ConsultarAsync($"""
            SELECT c.collation_name AS Value
            FROM sys.columns c
            WHERE c.object_id = OBJECT_ID({IdentidadeDbContext.Schema + ".Usuarios"}) AND c.name = 'Email'
            """);

        Assert.Equal("Latin1_General_100_CI_AS", Assert.Single(collations));
    }

    private async Task<List<string>> ConsultarAsync(FormattableString sql)
    {
        await using var contexto = banco.CriarContexto();
        return await contexto.Database.SqlQuery<string>(sql).ToListAsync(Cancelamento);
    }
}
