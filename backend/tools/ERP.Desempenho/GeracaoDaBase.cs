using System.Diagnostics;
using ERP.Pessoas.Domain;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Desempenho;

/// <summary>
/// Comando "gerar": cria a base de referência do RNF-04 no banco dedicado e confere o que foi gravado (D9 a D11 e D16 da atividade
/// 6.10). As contagens são em SQL direto, agrupadas pela empresa: o filtro de empresa do EF Core não vê as 10 de uma vez, e o
/// executor fica fora de backend/src (D10; ADR 0003, seção 3.5).
/// </summary>
internal static class GeracaoDaBase
{
    private const int PessoasPorLote = 1_000;

    // Limite de arquivo de dados por banco do SQL Server Express; o log não conta.
    private const long LimiteDoExpress = 10L * 1024 * 1024 * 1024;

    // O que cada tabela tem de ter por empresa, contado no domínio enquanto a base é criada.
    private static readonly Dictionary<string, Func<Pessoa, int>> _contagens = new()
    {
        ["Pessoas"] = _ => 1,
        ["Pessoas excluídas"] = pessoa => pessoa.Excluida ? 1 : 0,
        ["Enderecos"] = pessoa => pessoa.Enderecos.Count,
        ["Contatos"] = pessoa => pessoa.Contatos.Count,
        ["Clientes"] = pessoa => pessoa.Cliente is null ? 0 : 1,
        ["Fornecedores"] = pessoa => pessoa.Fornecedor is null ? 0 : 1,
        ["Vendedores"] = pessoa => pessoa.Vendedor is null ? 0 : 1,
        ["Transportadoras"] = pessoa => pessoa.Transportadora is null ? 0 : 1,
        ["Colaboradores"] = pessoa => pessoa.Colaborador is null ? 0 : 1,
        ["Fotos"] = _ => 0,
    };

    public static async Task<int> ExecutarAsync()
    {
        CancellationToken cancellationToken = CancellationToken.None;
        Stopwatch tempo = Stopwatch.StartNew();

        await using ApiEmMemoria api = new();
        await api.RecriarBancoAsync(cancellationToken);
        await using AsyncServiceScope escopo = api.Services.CreateAsyncScope();
        DbContext contexto = ApiEmMemoria.ContextoDePessoas(escopo);

        // Sem o crescimento do log durante a carga; os dados e os índices não mudam.
        _ = await contexto.Database.ExecuteSqlRawAsync("ALTER DATABASE CURRENT SET RECOVERY SIMPLE", cancellationToken);

        DadosDaBase dados = new();
        Dictionary<(string Tabela, Guid Empresa), long> esperado = [];
        List<(Guid Empresa, Pessoa Pessoa)> lote = new(PessoasPorLote);

        // A pessoa 1 de cada empresa, depois a 2, e assim por diante (D11).
        for (int numero = 1; numero <= DadosDaBase.PessoasPorEmpresa; numero++)
        {
            for (int empresa = 0; empresa < DadosDaBase.Empresas.Count; empresa++)
            {
                Pessoa pessoa = dados.Criar(empresa, numero);
                Somar(esperado, DadosDaBase.Empresas[empresa], pessoa);
                lote.Add((DadosDaBase.Empresas[empresa], pessoa));
            }

            if (lote.Count >= PessoasPorLote || numero == DadosDaBase.PessoasPorEmpresa)
            {
                await CargaEmMassa.GravarAsync(contexto, lote, cancellationToken);
                lote.Clear();
            }

            if (numero % 10_000 == 0)
            {
                Console.WriteLine($"{numero * DadosDaBase.Empresas.Count:N0} pessoas gravadas em {tempo.Elapsed:hh\\:mm\\:ss}");
            }
        }

        SqlConnection conexao = (SqlConnection)contexto.Database.GetDbConnection();
        Dictionary<(string Tabela, Guid Empresa), long> gravado = await ContarAsync(conexao, cancellationToken);
        long tamanho = await TamanhoDosDadosAsync(conexao, cancellationToken);

        int divergencias = 0;
        foreach ((string tabela, Guid empresa) in esperado.Keys.Union(gravado.Keys).Order())
        {
            long quantoEsperado = esperado.GetValueOrDefault((tabela, empresa));
            long quantoGravado = gravado.GetValueOrDefault((tabela, empresa));
            if (quantoEsperado != quantoGravado)
            {
                divergencias++;
                Console.Error.WriteLine($"Divergência em {tabela}, empresa {empresa}: esperado {quantoEsperado:N0}, gravado {quantoGravado:N0}");
            }
        }

        Console.WriteLine();
        Console.WriteLine($"Base gerada em {tempo.Elapsed:hh\\:mm\\:ss} ({DadosDaBase.Empresas.Count} empresas)");
        foreach (string tabela in _contagens.Keys)
        {
            long total = gravado.Where(par => par.Key.Tabela == tabela).Sum(par => par.Value);
            Console.WriteLine($"  {tabela}: {total:N0}");
        }

        Console.WriteLine($"Arquivo de dados: {tamanho / (1024.0 * 1024 * 1024):N2} GB (limite do Express: 10 GB)");

        if (divergencias > 0)
        {
            Console.Error.WriteLine($"Conferência recusada: {divergencias} divergências entre o enviado e o gravado.");
            return 1;
        }

        if (tamanho > LimiteDoExpress)
        {
            Console.Error.WriteLine("Conferência recusada: o arquivo de dados passou do limite do Express.");
            return 1;
        }

        Console.WriteLine("Conferência aprovada: o banco tem exatamente o que foi enviado, por tabela e por empresa.");
        return 0;
    }

    private static void Somar(Dictionary<(string Tabela, Guid Empresa), long> esperado, Guid empresa, Pessoa pessoa)
    {
        foreach ((string tabela, Func<Pessoa, int> contar) in _contagens)
        {
            esperado[(tabela, empresa)] = esperado.GetValueOrDefault((tabela, empresa)) + contar(pessoa);
        }
    }

    // Linhas por tabela e por empresa, com o TenantId explícito no agrupamento; os nomes vêm do mapeamento (schema pessoas).
    private static async Task<Dictionary<(string Tabela, Guid Empresa), long>> ContarAsync(
        SqlConnection conexao, CancellationToken cancellationToken)
    {
        Dictionary<(string Tabela, Guid Empresa), long> gravado = [];
        foreach (string tabela in _contagens.Keys)
        {
            string origem = tabela == "Pessoas excluídas"
                ? "[pessoas].[Pessoas] WHERE [Excluida] = 1"
                : $"[pessoas].[{tabela}]";

            await using SqlCommand comando = new(
                $"SELECT [TenantId], COUNT_BIG(*) FROM {origem} GROUP BY [TenantId]", conexao);
            await using SqlDataReader leitor = await comando.ExecuteReaderAsync(cancellationToken);
            while (await leitor.ReadAsync(cancellationToken))
            {
                gravado[(tabela, leitor.GetGuid(0))] = leitor.GetInt64(1);
            }
        }

        return gravado;
    }

    // Tamanho alocado do arquivo de dados (páginas de 8 KB), o que o Express limita.
    private static async Task<long> TamanhoDosDadosAsync(SqlConnection conexao, CancellationToken cancellationToken)
    {
        await using SqlCommand comando = new(
            "SELECT SUM(CAST([size] AS bigint)) * 8192 FROM sys.database_files WHERE [type] = 0", conexao);
        return (long)(await comando.ExecuteScalarAsync(cancellationToken))!;
    }
}
