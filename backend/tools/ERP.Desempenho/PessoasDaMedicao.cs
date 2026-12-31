using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using ERP.Pessoas.Domain;

namespace ERP.Desempenho;

/// <summary>
/// Corpos das pessoas que a medição cria pela Api (D9 e D25 da atividade 6.10): a de 3 papéis, 3 endereços e 3 contatos do CA-454, as de
/// 1 papel, 1 endereço e 1 contato do CA-455 e as vendedoras sem clientes do CA-456. Documento, e-mail e código de vendedor levam a marca
/// da execução, fora das faixas da base, para não colidir com as sobras de uma execução interrompida.
/// </summary>
internal sealed class PessoasDaMedicao
{
    // Como o corpo de um cliente da Api: enums pelo nome (a Api recusa o número) e sem os campos nulos ("não informado").
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private int _sequencia;

    /// <summary>Marca da execução, de 1000 a 9999, impressa no relatório.</summary>
    public int Marca { get; } = Random.Shared.Next(1_000, 10_000);

    /// <summary>Pessoa do CA-454: Cliente, Fornecedor e Transportadora; 3 endereços e 3 contatos.</summary>
    public JsonContent Completa() => Corpo(papeis: 3, enderecos: 3, contatos: 3, vendedora: false);

    /// <summary>Pessoa do CA-455: Cliente; 1 endereço e 1 contato.</summary>
    public JsonContent Simples() => Corpo(papeis: 1, enderecos: 1, contatos: 1, vendedora: false);

    /// <summary>Pessoa do CA-456: só o papel Vendedor, sem clientes vinculados; 1 endereço e 1 contato.</summary>
    public JsonContent Vendedora() => Corpo(papeis: 1, enderecos: 1, contatos: 1, vendedora: true);

    /// <summary>Alteração do CA-455: a pessoa devolvida pela gravação anterior, com a versão dela e outro nome.</summary>
    public static JsonContent Alteracao(JsonNode pessoa, int vez)
    {
        ArgumentNullException.ThrowIfNull(pessoa);

        pessoa["nome"] = $"Pessoa da Medição Alterada {vez}";
        return JsonContent.Create(pessoa, options: _json);
    }

    private JsonContent Corpo(int papeis, int enderecos, int contatos, bool vendedora)
    {
        int numero = ++_sequencia;

        // 10 dígitos: a marca e o número da pessoa na execução. O documento começa com 9, acima da faixa da base.
        string chave = $"{Marca}{numero:D6}";

        DadosCadastroPessoa dados = new()
        {
            Tipo = TipoPessoa.Fisica,
            Nome = $"Pessoa da Medição {chave}",
            Documento = $"9{chave}",
            Email = $"medicao{chave}@medicao.com.br",
            Celular = $"119{numero:D8}",
            DataNascimentoFundacao = new DateOnly(1990, 1, 1),
            IndicadorContribuinte = IndicadorContribuinte.NaoContribuinte,
            Situacao = SituacaoPessoa.Ativa,
            Cliente = vendedora ? null : new DadosCliente { LimiteCredito = 1_000m },
            Fornecedor = papeis >= 2 ? new DadosFornecedor { PrazoEntregaDias = 10, FretePadrao = TipoFrete.Cif } : null,
            Transportadora = papeis >= 3 ? new DadosTransportadora { SiteRastreio = "https://rastreio.exemplo.com.br" } : null,
            Vendedor = vendedora ? new DadosVendedor { Codigo = $"M{chave}", Ativo = true } : null,
            Enderecos = [.. Enumerable.Range(0, enderecos).Select(indice => Endereco(principal: indice == 0))],
            Contatos = [.. Enumerable.Range(1, contatos).Select(indice => new DadosContato { Nome = $"Contato {indice}", Departamento = "Compras" })],
        };

        return JsonContent.Create(dados, options: _json);
    }

    private static DadosEndereco Endereco(bool principal) => new()
    {
        NomeLocal = principal ? "Sede" : "Entrega",
        Cep = "01001000",
        Logradouro = "Praça da Sé",
        Numero = "100",
        Bairro = "Sé",
        Cidade = "São Paulo",
        Uf = "SP",
        CodigoIbge = "3550308",
        Principal = principal,
    };
}
