using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Desempenho;

/// <summary>
/// Comando "medir": as 10 variantes dos CA-452 a CA-456 pela Api em memória, na primeira empresa da base, com 10 aquecimentos descartados
/// e 100 medições cada, uma de cada vez (D4, D9, D16 a D18 e D23 a D26 da atividade 6.10). O cronômetro vai do envio até a leitura
/// completa do corpo; o token e o corpo são montados antes. As pessoas criadas são removidas no fim, sem cronômetro (D25).
/// </summary>
internal sealed class MedicaoDasOperacoes
{
    private const int Aquecimentos = 10;
    private const int Medicoes = 100;
    private const string Rota = "/api/pessoas";
    private const string Busca = "busca=silva&situacao=Todas&papel=Cliente";

#if DEBUG
    private const string Configuracao = "Debug";
#else
    private const string Configuracao = "Release";
#endif

    private readonly ApiEmMemoria _api;
    private readonly HttpClient _cliente;
    private readonly PessoasDaMedicao _pessoas = new();

    // Pessoas criadas e ainda não apagadas, para a remoção no fim (D25).
    private readonly HashSet<Guid> _criadas = [];

    private MedicaoDasOperacoes(ApiEmMemoria api, HttpClient cliente)
    {
        _api = api;
        _cliente = cliente;
    }

    // Um usuário de uma das empresas (D24).
    private static Guid Empresa => DadosDaBase.Empresas[0];

    public static async Task<int> ExecutarAsync()
    {
        CancellationToken cancellationToken = CancellationToken.None;
        DateTime inicio = DateTime.Now;
        Stopwatch duracao = Stopwatch.StartNew();

        await using ApiEmMemoria api = new();
        using HttpClient cliente = api.CreateClient();

        // Estado dos índices antes das medições (D26), pela conexão do contexto de Pessoas.
        IReadOnlyList<EstadoDosIndices.Indice> indices;
        long tamanho;
        string versaoDoSqlServer;
        await using (AsyncServiceScope escopo = api.Services.CreateAsyncScope())
        {
            DbContext contexto = ApiEmMemoria.ContextoDePessoas(escopo);
            await contexto.Database.OpenConnectionAsync(cancellationToken);
            SqlConnection conexao = (SqlConnection)contexto.Database.GetDbConnection();
            indices = await EstadoDosIndices.LerAsync(conexao, cancellationToken);
            tamanho = await EstadoDosIndices.TamanhoDosDadosAsync(conexao, cancellationToken);
            versaoDoSqlServer = await VersaoDoSqlServerAsync(conexao, cancellationToken);
        }

        MedicaoDasOperacoes medicao = new(api, cliente);
        List<Variante> variantes;
        try
        {
            variantes = await medicao.MedirAsync(cancellationToken);
        }
        finally
        {
            await medicao.RemoverAsync(cancellationToken);
        }

        return Imprimir(inicio, duracao.Elapsed, medicao._pessoas.Marca, versaoDoSqlServer, indices, tamanho, variantes);
    }

    private async Task<List<Variante>> MedirAsync(CancellationToken cancellationToken)
    {
        List<Variante> variantes = [];

        // CA-452 e CA-453: a última página vem do total da página 1, lido antes, sem cronômetro.
        int ultima = await TotalDePaginasAsync($"{Rota}?pagina=1", cancellationToken);
        variantes.Add(await MedirAsync("CA-452", 500, "listagem, página 1",
            _ => TempoAsync(HttpMethod.Get, $"{Rota}?pagina=1", HttpStatusCode.OK, cancellationToken)));
        variantes.Add(await MedirAsync("CA-452", 500, $"listagem, última página ({ultima})",
            _ => TempoAsync(HttpMethod.Get, $"{Rota}?pagina={ultima}", HttpStatusCode.OK, cancellationToken)));

        int ultimaDaBusca = await TotalDePaginasAsync($"{Rota}?{Busca}&pagina=1", cancellationToken);
        variantes.Add(await MedirAsync("CA-453", 500, "busca \"silva\", clientes, página 1",
            _ => TempoAsync(HttpMethod.Get, $"{Rota}?{Busca}&pagina=1", HttpStatusCode.OK, cancellationToken)));
        variantes.Add(await MedirAsync("CA-453", 500, $"busca \"silva\", clientes, última página ({ultimaDaBusca})",
            _ => TempoAsync(HttpMethod.Get, $"{Rota}?{Busca}&pagina={ultimaDaBusca}", HttpStatusCode.OK, cancellationToken)));

        // CA-454: a pessoa com 3 papéis, 3 endereços e 3 contatos, criada pela Api (D9).
        Guid completa = Id(await CadastrarAsync(_pessoas.Completa(), cancellationToken));
        variantes.Add(await MedirAsync("CA-454", 300, "consulta da pessoa com 3 papéis, 3 endereços e 3 contatos",
            _ => TempoAsync(HttpMethod.Get, $"{Rota}/{completa}", HttpStatusCode.OK, cancellationToken)));

        // CA-455: uma pessoa nova a cada cadastro; a alteração reenvia a pessoa devolvida pela anterior, com a versão nova.
        variantes.Add(await MedirAsync("CA-455", 500, "cadastro de pessoa com 1 papel, 1 endereço e 1 contato", async vez =>
        {
            (double tempo, JsonNode? corpo) =
                await ChamarAsync(HttpMethod.Post, Rota, _pessoas.Simples(), HttpStatusCode.Created, cancellationToken);
            _ = _criadas.Add(Id(corpo));
            return tempo;
        }));

        JsonNode pessoa = await CadastrarAsync(_pessoas.Simples(), cancellationToken);
        Guid alterada = Id(pessoa);
        variantes.Add(await MedirAsync("CA-455", 500, "alteração de pessoa com 1 papel, 1 endereço e 1 contato", async vez =>
        {
            (double tempo, JsonNode? corpo) = await ChamarAsync(
                HttpMethod.Put, $"{Rota}/{alterada}", PessoasDaMedicao.Alteracao(pessoa, vez), HttpStatusCode.OK, cancellationToken);
            pessoa = corpo!;
            return tempo;
        }));

        // CA-456: um ciclo por vendedora nova (sem clientes): exclusão, restauração, exclusão sem cronômetro e exclusão definitiva.
        List<double> exclusoes = [];
        List<double> restauracoes = [];
        List<double> definitivas = [];
        for (int vez = 0; vez < Aquecimentos + Medicoes; vez++)
        {
            Guid vendedora = Id(await CadastrarAsync(_pessoas.Vendedora(), cancellationToken));
            double exclusao = await TempoAsync(HttpMethod.Delete, $"{Rota}/{vendedora}", HttpStatusCode.NoContent, cancellationToken);
            double restauracao =
                await TempoAsync(HttpMethod.Post, $"{Rota}/{vendedora}/restauracao", HttpStatusCode.OK, cancellationToken);
            _ = await TempoAsync(HttpMethod.Delete, $"{Rota}/{vendedora}", HttpStatusCode.NoContent, cancellationToken);
            double definitiva = await TempoAsync(
                HttpMethod.Post, $"{Rota}/{vendedora}/exclusao-definitiva", HttpStatusCode.NoContent, cancellationToken);
            _ = _criadas.Remove(vendedora);

            if (vez >= Aquecimentos)
            {
                exclusoes.Add(exclusao);
                restauracoes.Add(restauracao);
                definitivas.Add(definitiva);
            }
        }

        variantes.Add(new Variante("CA-456", 500, "exclusão de vendedora sem clientes", exclusoes));
        variantes.Add(new Variante("CA-456", 500, "restauração de vendedora sem clientes", restauracoes));
        variantes.Add(new Variante("CA-456", 500, "exclusão definitiva de vendedora sem clientes", definitivas));
        return variantes;
    }

    // 10 aquecimentos descartados e 100 medições, uma de cada vez (D4); a chamada recebe o número da vez, a partir de 0.
    private static async Task<Variante> MedirAsync(string criterio, int limite, string descricao, Func<int, Task<double>> chamada)
    {
        for (int vez = 0; vez < Aquecimentos; vez++)
        {
            _ = await chamada(vez);
        }

        List<double> tempos = [];
        for (int vez = Aquecimentos; vez < Aquecimentos + Medicoes; vez++)
        {
            tempos.Add(await chamada(vez));
        }

        return new Variante(criterio, limite, descricao, tempos);
    }

    private async Task<double> TempoAsync(HttpMethod metodo, string rota, HttpStatusCode esperado, CancellationToken cancellationToken) =>
        (await ChamarAsync(metodo, rota, corpo: null, esperado, cancellationToken)).Tempo;

    private async Task<JsonNode> CadastrarAsync(JsonContent corpo, CancellationToken cancellationToken)
    {
        (_, JsonNode? pessoa) = await ChamarAsync(HttpMethod.Post, Rota, corpo, HttpStatusCode.Created, cancellationToken);
        _ = _criadas.Add(Id(pessoa));
        return pessoa!;
    }

    private async Task<int> TotalDePaginasAsync(string rota, CancellationToken cancellationToken)
    {
        (_, JsonNode? pagina) = await ChamarAsync(HttpMethod.Get, rota, corpo: null, HttpStatusCode.OK, cancellationToken);
        return pagina!["totalPaginas"]!.GetValue<int>();
    }

    // O token e o corpo ficam prontos antes do cronômetro; uma resposta inesperada para a medição com a recusa da Api.
    private async Task<(double Tempo, JsonNode? Corpo)> ChamarAsync(
        HttpMethod metodo, string rota, JsonContent? corpo, HttpStatusCode esperado, CancellationToken cancellationToken)
    {
        using HttpRequestMessage requisicao = _api.Requisicao(metodo, rota, Empresa);
        if (corpo is not null)
        {
            await corpo.LoadIntoBufferAsync(cancellationToken);
            requisicao.Content = corpo;
        }

        long inicio = Stopwatch.GetTimestamp();
        using HttpResponseMessage resposta = await _cliente.SendAsync(requisicao, cancellationToken);
        string texto = await resposta.Content.ReadAsStringAsync(cancellationToken);
        double tempo = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;

        if (resposta.StatusCode != esperado)
        {
            throw new InvalidOperationException(
                $"{metodo} {rota}: esperado {(int)esperado}, recebido {(int)resposta.StatusCode}. {texto}");
        }

        return (tempo, texto.Length == 0 ? null : JsonNode.Parse(texto));
    }

    // Exclusão (a já excluída é recusada e segue) e exclusão definitiva de cada pessoa criada, sem cronômetro (D25).
    private async Task RemoverAsync(CancellationToken cancellationToken)
    {
        int removidas = 0;
        foreach (Guid id in _criadas)
        {
            try
            {
                using (HttpRequestMessage exclusao = _api.Requisicao(HttpMethod.Delete, $"{Rota}/{id}", Empresa))
                {
                    (await _cliente.SendAsync(exclusao, cancellationToken)).Dispose();
                }

                _ = await ChamarAsync(
                    HttpMethod.Post, $"{Rota}/{id}/exclusao-definitiva", corpo: null, HttpStatusCode.NoContent, cancellationToken);
                removidas++;
            }
            catch (InvalidOperationException erro)
            {
                Console.Error.WriteLine($"Pessoa da medição não removida ({id}): {erro.Message}");
            }
        }

        Console.WriteLine($"Pessoas da medição removidas: {removidas} de {_criadas.Count}.");
    }

    private static async Task<string> VersaoDoSqlServerAsync(SqlConnection conexao, CancellationToken cancellationToken)
    {
        await using SqlCommand comando = new(
            "SELECT CAST(SERVERPROPERTY('ProductVersion') AS nvarchar(128)) + N' ' + CAST(SERVERPROPERTY('Edition') AS nvarchar(128))",
            conexao);
        return (string)(await comando.ExecuteScalarAsync(cancellationToken))!;
    }

    private static Guid Id(JsonNode? pessoa) => pessoa!["id"]!.GetValue<Guid>();

    private static int Imprimir(
        DateTime inicio, TimeSpan duracao, int marca, string versaoDoSqlServer,
        IReadOnlyList<EstadoDosIndices.Indice> indices, long tamanho, List<Variante> variantes)
    {
        Console.WriteLine();
        Console.WriteLine($"Medição de desempenho (RNF-04) em {inicio:yyyy-MM-dd HH:mm}, duração {duracao:hh\\:mm\\:ss}, marca {marca}");
        Console.WriteLine($"Máquina: {RuntimeInformation.OSDescription}, {Environment.ProcessorCount} processadores, .NET {Environment.Version}");
        Console.WriteLine($"SQL Server: {versaoDoSqlServer}; banco ERP_Desempenho, arquivo de dados com {tamanho / (1024.0 * 1024 * 1024):N2} GB");
        Console.WriteLine($"Executor: build {Configuracao}; Api em memória em Production (D17), registros a partir de Warning (D18)");
        Console.WriteLine($"Empresa medida: {Empresa} (D24); {Aquecimentos} aquecimentos e {Medicoes} medições por variante (D4)");

        Console.WriteLine();
        Console.WriteLine("Índices antes das medições (* clusterizado): fragmentação, ocupação das páginas, páginas");
        foreach (EstadoDosIndices.Indice indice in indices)
        {
            Console.WriteLine(
                $"  {(indice.Clusterizado ? "*" : " ")} {indice.Tabela}.{indice.Nome}: {indice.Fragmentacao:N1}%, {indice.Ocupacao:N1}%, {indice.Paginas:N0}");
        }

        Console.WriteLine();
        Console.WriteLine("Variantes (ms): p50, p95, máximo");
        foreach (Variante variante in variantes)
        {
            Console.WriteLine(
                $"  {variante.Criterio} {variante.Descricao}: {variante.Percentil(50):N1}, {variante.Percentil(95):N1}, {variante.Tempos.Max():N1}");
        }

        Console.WriteLine();
        Console.WriteLine("Critérios (pior p95 das variantes contra o limite)");
        int naoAtendidos = 0;
        foreach (IGrouping<string, Variante> criterio in variantes.GroupBy(variante => variante.Criterio))
        {
            double piorP95 = criterio.Max(variante => variante.Percentil(95));
            int limite = criterio.First().Limite;
            bool atendido = piorP95 <= limite;
            naoAtendidos += atendido ? 0 : 1;
            Console.WriteLine($"  {criterio.Key}: {piorP95:N1} ms, limite {limite} ms: {(atendido ? "atendido" : "NÃO ATENDIDO")}");
        }

        Console.WriteLine();
        Console.WriteLine(naoAtendidos == 0
            ? "Resultado: todos os limites do RNF-04 atendidos."
            : $"Resultado: {naoAtendidos} critério(s) fora do limite do RNF-04.");
        return naoAtendidos == 0 ? 0 : 1;
    }

    private sealed record Variante(string Criterio, int Limite, string Descricao, List<double> Tempos)
    {
        // Pela posição mais próxima (nearest rank): o p95 de 100 medições é a 95ª menor, um valor medido.
        public double Percentil(double percentual)
        {
            double[] ordenados = [.. Tempos.Order()];
            int posicao = (int)Math.Ceiling(percentual / 100 * ordenados.Length) - 1;
            return ordenados[Math.Max(posicao, 0)];
        }
    }
}
