using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace ERP.Api.Tests;

/// <summary>
/// Cadastro e consulta por id pela Api (passo 7a da D12): o contrato JSON, as respostas (CA-E06-05), os padrões do cadastro
/// (CA-E06-03, última cláusula) e a consulta do RF-10, inclusive a pessoa de outra empresa (TESTE-02, parte da consulta). Cada
/// teste usa uma empresa nova, pelo token: os dados de um não aparecem no outro.
/// </summary>
public class PessoasEndpointsTests(ApiDeTeste api)
{
    private const string Rota = "/api/pessoas";

    /// <summary>Pessoa jurídica ativa com o papel Cliente, um endereço principal e um contato (CA-424 e CA-E06-05).</summary>
    private const string PessoaJuridicaCliente = """
        {
          "tipo": "Juridica",
          "nome": "Comercial Exemplo Ltda",
          "email": "contato@exemplo.com.br",
          "documento": "11.222.333/0001-81",
          "cliente": { "limiteCredito": 1500.00, "descontoFixo": 5.00 },
          "enderecos": [
            {
              "nomeLocal": "Matriz", "cep": "01001-000", "logradouro": "Praça da Sé", "numero": "100",
              "bairro": "Sé", "cidade": "São Paulo", "uf": "SP", "principal": true
            }
          ],
          "contatos": [ { "nome": "Ana Souza", "email": "ana@exemplo.com.br" } ]
        }
        """;

    private const string PessoaBloqueada =
        """{"tipo": "Fisica", "nome": "Maria Silva", "email": "maria@exemplo.com.br", "situacao": "Bloqueada"}""";

    private readonly HttpClient _cliente = api.Cliente(ApiDeTeste.NovaOrigem());

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task O_cadastro_responde_201_com_o_Location_da_consulta_e_a_pessoa_no_contrato_de_alteracao()
    {
        string token = api.MontarToken();

        using HttpResponseMessage cadastro = await EnviarAsync(HttpMethod.Post, Rota, token, PessoaJuridicaCliente);

        Assert.Equal(HttpStatusCode.Created, cadastro.StatusCode);
        JsonNode corpo = await CorpoAsync(cadastro);
        Guid id = corpo["id"]!.GetValue<Guid>();
        Assert.Equal($"{Rota}/{id}", cadastro.Headers.Location!.AbsolutePath);
        Assert.False(string.IsNullOrEmpty(corpo["versao"]!.GetValue<string>()));
        Assert.False(corpo["excluida"]!.GetValue<bool>());
        Assert.All(corpo["papeisRetirados"]!.AsObject(), papel => Assert.Null(papel.Value));
        Assert.NotEqual(Guid.Empty, corpo["enderecos"]![0]!["id"]!.GetValue<Guid>());
        Assert.NotEqual(Guid.Empty, corpo["contatos"]![0]!["id"]!.GetValue<Guid>());

        using HttpResponseMessage consulta = await EnviarAsync(HttpMethod.Get, cadastro.Headers.Location.ToString(), token);

        Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
        JsonNode corpoDaConsulta = await CorpoAsync(consulta);
        Assert.True(JsonNode.DeepEquals(corpo, corpoDaConsulta));
        Assert.DoesNotContain(NomesDasPropriedades(corpo), EhDeEmpresa);
        Assert.DoesNotContain(NomesDasPropriedades(corpoDaConsulta), EhDeEmpresa);
    }

    [Fact]
    public async Task O_cadastro_sem_os_campos_com_padrao_e_aceito_com_os_padroes_do_dominio()
    {
        const string semOsPadroes = """
            {"tipo": "Fisica", "nome": "Maria Silva", "email": "maria@exemplo.com.br", "fornecedor": {}, "vendedor": {}}
            """;

        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Post, Rota, api.MontarToken(), semOsPadroes);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        JsonNode pessoa = await CorpoAsync(resposta);
        Assert.Equal("Ativa", pessoa["situacao"]!.GetValue<string>());
        Assert.Equal("NaoContribuinte", pessoa["indicadorContribuinte"]!.GetValue<string>());
        Assert.True(pessoa["consumidorFinal"]!.GetValue<bool>());
        Assert.Equal("Nenhum", pessoa["fornecedor"]!["fretePadrao"]!.GetValue<string>());
        Assert.True(pessoa["vendedor"]!["ativo"]!.GetValue<bool>());
    }

    [Theory]
    [InlineData("""{"tipo": 2, "nome": "Comercial", "email": "c@exemplo.com.br"}""", "tipo")]
    [InlineData("""{"tipo": "Mista", "nome": "Comercial", "email": "c@exemplo.com.br"}""", "tipo")]
    [InlineData("""{"tipo": "Fisica", "nome": "Maria", "email": "m@exemplo.com.br", "situacao": "1"}""", "situacao")]
    public async Task O_enum_que_nao_e_o_nome_de_uma_opcao_responde_400_com_o_campo(string corpo, string campo)
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Post, Rota, api.MontarToken(), corpo);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest,
            $$"""[{"codigo": "Requisicao.ValorInvalido", "mensagem": "O valor informado não é válido para este campo.", "campo": "{{campo}}"}]""");
    }

    [Fact]
    [Trait("CA", "CA-424")]
    public async Task A_consulta_apresenta_os_dados_comuns_o_documento_a_situacao_o_papel_o_endereco_e_o_contato()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);

        JsonNode pessoa = await ConsultarAsync(token, id);

        Assert.Equal("Juridica", pessoa["tipo"]!.GetValue<string>());
        Assert.Equal("Comercial Exemplo Ltda", pessoa["nome"]!.GetValue<string>());
        Assert.Equal("contato@exemplo.com.br", pessoa["email"]!.GetValue<string>());
        Assert.Equal("11222333000181", pessoa["documento"]!.GetValue<string>());
        Assert.Equal("Ativa", pessoa["situacao"]!.GetValue<string>());
        Assert.False(pessoa["excluida"]!.GetValue<bool>());
        Assert.Equal(1500.00m, pessoa["cliente"]!["limiteCredito"]!.GetValue<decimal>());
        Assert.Equal(5.00m, pessoa["cliente"]!["descontoFixo"]!.GetValue<decimal>());
        JsonNode endereco = Assert.Single(pessoa["enderecos"]!.AsArray())!;
        Assert.Equal("Matriz", endereco["nomeLocal"]!.GetValue<string>());
        Assert.True(endereco["principal"]!.GetValue<bool>());
        JsonNode contato = Assert.Single(pessoa["contatos"]!.AsArray())!;
        Assert.Equal("Ana Souza", contato["nome"]!.GetValue<string>());
    }

    [Fact]
    [Trait("CA", "CA-425")]
    public async Task A_pessoa_de_outra_empresa_e_recusada_como_a_inexistente_e_continua_intacta()
    {
        string tokenDaOutraEmpresa = api.MontarToken();
        Guid id = await CadastrarAsync(tokenDaOutraEmpresa, PessoaJuridicaCliente);
        JsonNode antes = await ConsultarAsync(tokenDaOutraEmpresa, id);

        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Get, $"{Rota}/{id}", api.MontarToken());

        await AssertNaoEncontradaAsync(resposta);
        Assert.True(JsonNode.DeepEquals(antes, await ConsultarAsync(tokenDaOutraEmpresa, id)));
    }

    [Fact]
    [Trait("CA", "CA-426")]
    public async Task A_pessoa_que_nao_existe_e_recusada_como_nao_encontrada()
    {
        using HttpResponseMessage resposta =
            await EnviarAsync(HttpMethod.Get, $"{Rota}/{Guid.CreateVersion7()}", api.MontarToken());

        await AssertNaoEncontradaAsync(resposta);
    }

    [Fact]
    [Trait("CA", "CA-427")]
    public async Task A_pessoa_excluida_e_apresentada_com_o_papel_o_endereco_e_o_contato_marcada_como_excluida()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);
        await PrepararAsync(token, id, "exclusao");

        JsonNode pessoa = await ConsultarAsync(token, id);

        Assert.True(pessoa["excluida"]!.GetValue<bool>());
        Assert.Equal("Comercial Exemplo Ltda", pessoa["nome"]!.GetValue<string>());
        Assert.Equal(1500.00m, pessoa["cliente"]!["limiteCredito"]!.GetValue<decimal>());
        Assert.Single(pessoa["enderecos"]!.AsArray());
        Assert.Single(pessoa["contatos"]!.AsArray());
    }

    [Fact]
    [Trait("CA", "CA-428")]
    public async Task A_pessoa_bloqueada_e_apresentada_com_a_situacao_Bloqueada()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaBloqueada);

        JsonNode pessoa = await ConsultarAsync(token, id);

        Assert.Equal("Bloqueada", pessoa["situacao"]!.GetValue<string>());
        Assert.False(pessoa["excluida"]!.GetValue<bool>());
    }

    [Fact]
    [Trait("CA", "CA-429")]
    public async Task O_papel_retirado_vem_nos_papeis_retirados_com_os_dados_guardados()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, """
            {
              "tipo": "Juridica", "nome": "Comercial Exemplo Ltda", "email": "contato@exemplo.com.br",
              "cliente": { "limiteCredito": 1500.00 }, "fornecedor": { "prazoEntregaDias": 7 }
            }
            """);
        await PrepararAsync(token, id, "retirada-do-cliente");

        JsonNode pessoa = await ConsultarAsync(token, id);

        Assert.Null(pessoa["cliente"]);
        Assert.Equal(7, pessoa["fornecedor"]!["prazoEntregaDias"]!.GetValue<int>());
        Assert.Equal(1500.00m, pessoa["papeisRetirados"]!["cliente"]!["limiteCredito"]!.GetValue<decimal>());
        Assert.Null(pessoa["papeisRetirados"]!["fornecedor"]);
    }

    [Fact]
    [Trait("CA", "CA-434")]
    public async Task A_pessoa_excluida_de_outra_empresa_e_recusada_sem_nenhum_dado_e_continua_intacta()
    {
        string tokenDaOutraEmpresa = api.MontarToken();
        Guid id = await CadastrarAsync(tokenDaOutraEmpresa, PessoaJuridicaCliente);
        await PrepararAsync(tokenDaOutraEmpresa, id, "exclusao");
        JsonNode antes = await ConsultarAsync(tokenDaOutraEmpresa, id);
        Assert.True(antes["excluida"]!.GetValue<bool>());

        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Get, $"{Rota}/{id}", api.MontarToken());

        await AssertNaoEncontradaAsync(resposta);
        Assert.True(JsonNode.DeepEquals(antes, await ConsultarAsync(tokenDaOutraEmpresa, id)));
    }

    [Fact]
    [Trait("CA", "CA-474")]
    public async Task A_pessoa_excluida_quando_bloqueada_vem_excluida_com_a_situacao_guardada()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaBloqueada);
        await PrepararAsync(token, id, "exclusao");

        JsonNode pessoa = await ConsultarAsync(token, id);

        Assert.True(pessoa["excluida"]!.GetValue<bool>());
        Assert.Equal("Bloqueada", pessoa["situacao"]!.GetValue<string>());
    }

    [Fact]
    public async Task O_id_que_nao_e_um_Guid_responde_400_com_o_campo_id()
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Get, $"{Rota}/abc", api.MontarToken());

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest,
            """[{"codigo": "Requisicao.ValorInvalido", "mensagem": "O valor informado não é válido para este campo.", "campo": "id"}]""");
    }

    // A recusa traz só o formato do ADR 0006, sem nenhum dado da pessoa (CA-434), igual para a inexistente e a de outra empresa.
    private static async Task AssertNaoEncontradaAsync(HttpResponseMessage resposta)
    {
        JsonNode corpo = await CorpoAsync(resposta);

        AssertErros(resposta.StatusCode, corpo, HttpStatusCode.NotFound,
            """[{"codigo": "Pessoa.NaoEncontrada", "mensagem": "A pessoa não foi encontrada."}]""");
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        Assert.Equal("A pessoa não foi encontrada.", corpo["title"]!.GetValue<string>());
        Assert.All(corpo.AsObject(), p => Assert.Contains(p.Key, (string[])["type", "title", "status", "traceId", "erros"]));
    }

    private static void AssertErros(HttpStatusCode status, JsonNode corpo, HttpStatusCode esperado, string erros)
    {
        Assert.Equal(esperado, status);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(erros), corpo["erros"]), corpo.ToJsonString());
    }

    private async Task<HttpResponseMessage> EnviarAsync(HttpMethod metodo, string rota, string token, string? json = null)
    {
        using HttpRequestMessage requisicao = new(metodo, rota);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (json is not null)
        {
            requisicao.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        return await _cliente.SendAsync(requisicao, Cancelamento);
    }

    private async Task<Guid> CadastrarAsync(string token, string json)
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Post, Rota, token, json);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return (await CorpoAsync(resposta))["id"]!.GetValue<Guid>();
    }

    private async Task<JsonNode> ConsultarAsync(string token, Guid id)
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Get, $"{Rota}/{id}", token);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await CorpoAsync(resposta);
    }

    private async Task PrepararAsync(string token, Guid id, string operacao)
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Post, $"/{PreparacaoDePessoas.Rota}/{id}/{operacao}", token);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
    }

    private static async Task<JsonNode> CorpoAsync(HttpResponseMessage resposta) =>
        JsonNode.Parse(await resposta.Content.ReadAsStringAsync(Cancelamento))!;

    private static IEnumerable<string> NomesDasPropriedades(JsonNode? no) => no switch
    {
        JsonObject objeto => objeto.SelectMany(p => NomesDasPropriedades(p.Value).Prepend(p.Key)),
        JsonArray lista => lista.SelectMany(NomesDasPropriedades),
        _ => [],
    };

    private static bool EhDeEmpresa(string nome) =>
        nome.Contains("tenant", StringComparison.OrdinalIgnoreCase) || nome.Contains("empresa", StringComparison.OrdinalIgnoreCase);
}
