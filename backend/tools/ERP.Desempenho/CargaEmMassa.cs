using System.Data;
using ERP.Pessoas.Domain;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ERP.Desempenho;

/// <summary>
/// Grava um lote de pessoas pelo SqlBulkCopy, com as tabelas, as colunas e as conversões do modelo do EF Core, sem gravar por ele
/// (D2, D9 e D10 da atividade 6.10). Fora de backend/src: não passa pelo interceptor de empresa nem pelo TESTE-08.
/// </summary>
internal static class CargaEmMassa
{
    // Mesmo nome da shadow property do TenantDbContext (ADR 0003, seção 3.1), público na BuildingBlocks.Infrastructure.
    private const string TenantIdProperty = ERP.BuildingBlocks.Infrastructure.TenantDbContext.TenantIdProperty;

    /// <summary>Grava o lote na ordem dada, que é a de criação dos Id (PENDÊNCIA-17), e limpa o rastreador no fim.</summary>
    public static async Task GravarAsync(
        DbContext contexto, IEnumerable<(Guid Empresa, Pessoa Pessoa)> lote, CancellationToken cancellationToken)
    {
        // Linhas de cada tipo de entidade, na ordem em que o lote é percorrido.
        Dictionary<IEntityType, List<EntityEntry>> linhas = [];
        foreach ((Guid empresa, Pessoa pessoa) in lote)
        {
            EntityEntry entrada = contexto.Add(pessoa);
            Incluir(linhas, entrada, empresa);
            foreach (NavigationEntry navegacao in entrada.Navigations)
            {
                foreach (object filha in Filhas(navegacao))
                {
                    Incluir(linhas, contexto.Entry(filha), empresa);
                }
            }
        }

        SqlConnection conexao = (SqlConnection)contexto.Database.GetDbConnection();
        if (conexao.State != ConnectionState.Open)
        {
            await conexao.OpenAsync(cancellationToken);
        }

        // A tabela das pessoas antes das filhas, pelas chaves estrangeiras verificadas (CheckConstraints).
        foreach ((IEntityType tipo, List<EntityEntry> entradas) in linhas.OrderBy(par => par.Key.GetForeignKeys().Any()))
        {
            await CopiarAsync(conexao, tipo, entradas, cancellationToken);
        }

        contexto.ChangeTracker.Clear();
    }

    // Como o interceptor da aplicação na inclusão: a empresa em toda entidade do lote (TenantSaveChangesInterceptor).
    private static void Incluir(Dictionary<IEntityType, List<EntityEntry>> linhas, EntityEntry entrada, Guid empresa)
    {
        entrada.Property(TenantIdProperty).CurrentValue = empresa;
        if (!linhas.TryGetValue(entrada.Metadata, out List<EntityEntry>? entradas))
        {
            entradas = [];
            linhas.Add(entrada.Metadata, entradas);
        }

        entradas.Add(entrada);
    }

    private static IEnumerable<object> Filhas(NavigationEntry navegacao) => navegacao switch
    {
        CollectionEntry colecao => colecao.CurrentValue?.Cast<object>() ?? [],
        ReferenceEntry { CurrentValue: { } filha } => [filha],
        _ => [],
    };

    private static async Task CopiarAsync(
        SqlConnection conexao, IEntityType tipo, List<EntityEntry> entradas, CancellationToken cancellationToken)
    {
        StoreObjectIdentifier tabela = StoreObjectIdentifier.Table(tipo.GetTableName()!, tipo.GetSchema());

        // Sem a RowVersion, preenchida pelo banco.
        IProperty[] propriedades = [.. tipo.GetProperties().Where(p => p.ValueGenerated != ValueGenerated.OnAddOrUpdate)];

        using DataTable dados = new();
        foreach (IProperty propriedade in propriedades)
        {
            Type tipoNoBanco = propriedade.GetTypeMapping().Converter?.ProviderClrType ?? propriedade.ClrType;
            tipoNoBanco = Nullable.GetUnderlyingType(tipoNoBanco) ?? tipoNoBanco;
            _ = dados.Columns.Add(propriedade.GetColumnName(tabela)!, tipoNoBanco == typeof(DateOnly) ? typeof(DateTime) : tipoNoBanco);
        }

        foreach (EntityEntry entrada in entradas)
        {
            _ = dados.Rows.Add([.. propriedades.Select(propriedade => ValorNoBanco(entrada, propriedade))]);
        }

        using SqlBulkCopy copia = new(conexao, SqlBulkCopyOptions.CheckConstraints, externalTransaction: null)
        {
            DestinationTableName = $"[{tabela.Schema}].[{tabela.Name}]",
            BulkCopyTimeout = 0,
        };
        foreach (DataColumn coluna in dados.Columns)
        {
            _ = copia.ColumnMappings.Add(coluna.ColumnName, coluna.ColumnName);
        }

        await copia.WriteToServerAsync(dados, cancellationToken);
    }

    // A conversão do mapeamento (explícita, como a do documento, ou padrão, como a dos enums); a data vai como DateTime, que o
    // SqlBulkCopy aceita numa coluna date.
    private static object ValorNoBanco(EntityEntry entrada, IProperty propriedade)
    {
        object? valor = entrada.Property(propriedade).CurrentValue;
        if (valor is not null && propriedade.GetTypeMapping().Converter is { } conversor)
        {
            valor = conversor.ConvertToProvider(valor);
        }

        return valor switch
        {
            null => DBNull.Value,
            DateOnly data => data.ToDateTime(TimeOnly.MinValue),
            _ => valor,
        };
    }
}
