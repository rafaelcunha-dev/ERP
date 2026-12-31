using Microsoft.Data.SqlClient;

namespace ERP.Desempenho;

/// <summary>
/// Estado físico dos índices das tabelas de pessoas e tamanho do banco, por SQL direto no banco dedicado (D20, D21 e D26 da atividade
/// 6.10): a evidência da PENDÊNCIA-17 no relatório da medição. Lê só a estrutura dos índices, nenhuma linha das empresas.
/// </summary>
internal static class EstadoDosIndices
{
    /// <summary>Um índice no nível folha: fragmentação e ocupação em percentual, e o número de páginas de 8 KB.</summary>
    public sealed record Indice(
        string Tabela, string Nome, bool Clusterizado, double Fragmentacao, double Ocupacao, long Paginas);

    /// <summary>Os índices do schema pessoas, os clusterizados primeiro, no modo SAMPLED (amostra de 1% nos índices grandes).</summary>
    public static async Task<IReadOnlyList<Indice>> LerAsync(SqlConnection conexao, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(conexao);

        await using SqlCommand comando = new(
            """
            SELECT t.[name], i.[name], CAST(CASE WHEN i.[type] = 1 THEN 1 ELSE 0 END AS bit),
                   e.[avg_fragmentation_in_percent], e.[avg_page_space_used_in_percent], e.[page_count]
            FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'SAMPLED') AS e
            JOIN sys.indexes AS i ON i.[object_id] = e.[object_id] AND i.[index_id] = e.[index_id]
            JOIN sys.tables AS t ON t.[object_id] = e.[object_id]
            WHERE SCHEMA_NAME(t.[schema_id]) = 'pessoas' AND e.[alloc_unit_type_desc] = 'IN_ROW_DATA'
              AND e.[index_level] = 0 AND i.[type] IN (1, 2)
            ORDER BY t.[name], i.[type], i.[name]
            """,
            conexao);

        List<Indice> indices = [];
        await using SqlDataReader leitor = await comando.ExecuteReaderAsync(cancellationToken);
        while (await leitor.ReadAsync(cancellationToken))
        {
            indices.Add(new Indice(
                leitor.GetString(0), leitor.GetString(1), leitor.GetBoolean(2),
                leitor.GetDouble(3), leitor.IsDBNull(4) ? 0 : leitor.GetDouble(4), leitor.GetInt64(5)));
        }

        return indices;
    }

    /// <summary>Tamanho alocado do arquivo de dados, em bytes (páginas de 8 KB), o que o Express limita (D21).</summary>
    public static async Task<long> TamanhoDosDadosAsync(SqlConnection conexao, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(conexao);

        await using SqlCommand comando = new(
            "SELECT SUM(CAST([size] AS bigint)) * 8192 FROM sys.database_files WHERE [type] = 0", conexao);
        return (long)(await comando.ExecuteScalarAsync(cancellationToken))!;
    }
}
