using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using ERP.Identidade.Application;

namespace ERP.Api.Tests;

/// <summary>
/// Cadastro e consulta por id pela Api (passos 7a e 7b da D12): o contrato JSON, as respostas (CA-E06-05), os padrões do cadastro
/// (CA-E06-03, última cláusula), a consulta do RF-10, inclusive a pessoa de outra empresa (TESTE-02, parte da consulta), e as
/// recusas do cadastro no formato único, com a empresa só do token (TESTE-04) e o documento repetido por empresa (TESTE-06).
/// Cada teste usa uma empresa nova, pelo token: os dados de um não aparecem no outro.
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

    // Recusas e isolamento do cadastro (passo 7b da D12).

    [Fact]
    public async Task As_recusas_do_dominio_e_a_da_unicidade_vem_juntas_no_formato_unico_na_ordem_dos_campos()
    {
        string token = api.MontarToken();
        await CadastrarAsync(token, PessoaJuridicaCliente);

        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Post, Rota, token, """
            {"tipo": "Juridica", "nome": "", "email": "ana.empresa.com", "documento": "11222333000181"}
            """);

        JsonNode corpo = await CorpoAsync(resposta);
        AssertErros(resposta.StatusCode, corpo, HttpStatusCode.BadRequest, """
            [
              {"codigo": "Pessoa.Nome.Obrigatorio", "mensagem": "O nome ou razão social é obrigatório.", "campo": "nome"},
              {"codigo": "Pessoa.Email.FormatoInvalido", "mensagem": "O e-mail não está num formato válido.", "campo": "email"},
              {"codigo": "Pessoa.Documento.JaCadastrado", "mensagem": "O CNPJ já pertence a outra pessoa.", "campo": "documento"}
            ]
            """);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        Assert.Equal("O nome ou razão social é obrigatório.", corpo["title"]!.GetValue<string>());
        Assert.Equal(1, await QuantidadeAsync(token));
    }

    [Theory]
    [InlineData("""{"tipo": "Fisica", "nome": "Maria Silva",""", null)]
    [InlineData("""{"tipo": "Fisica", "nome": "Maria Silva", "email": "maria@exemplo.com.br", "dataNascimentoFundacao": "ontem"}""", "dataNascimentoFundacao")]
    public async Task A_falha_de_leitura_do_JSON_sai_no_formato_unico_e_nada_e_gravado(string corpo, string? campo)
    {
        string token = api.MontarToken();

        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Post, Rota, token, corpo);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        JsonNode recusa = await CorpoAsync(resposta);
        JsonNode erro = Assert.Single(recusa["erros"]!.AsArray())!;
        Assert.Equal(campo is null ? "Requisicao.CorpoInvalido" : "Requisicao.ValorInvalido", erro["codigo"]!.GetValue<string>());
        Assert.Equal(campo, erro["campo"]?.GetValue<string>());
        Assert.Null(recusa["errors"]);
        Assert.Equal(0, await QuantidadeAsync(token));
    }

    [Fact]
    public async Task O_erro_de_um_item_da_lista_traz_o_campo_com_a_posicao_do_item()
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Post, Rota, api.MontarToken(), """
            {
              "tipo": "Fisica", "nome": "Maria Silva", "email": "maria@exemplo.com.br",
              "enderecos": [
                {
                  "nomeLocal": "Casa", "cep": "01001-000", "logradouro": "Praça da Sé", "numero": "100",
                  "bairro": "Sé", "cidade": "São Paulo", "uf": "SP", "principal": true
                },
                {
                  "nomeLocal": "Entrega", "cep": "123", "logradouro": "Rua A", "numero": "1",
                  "bairro": "Centro", "cidade": "São Paulo", "uf": "SP"
                }
              ],
              "contatos": [
                { "nome": "Ana Souza", "email": "ana.exemplo.com.br" },
                { "nome": "João Lima", "email": "joao@exemplo.com.br" }
              ]
            }
            """);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest, """
            [
              {
                "codigo": "Endereco.Cep.Invalido",
                "mensagem": "O CEP é inválido: informe 8 dígitos, com ou sem hífen (00000-000).",
                "campo": "enderecos[1].cep"
              },
              {
                "codigo": "Contato.Email.FormatoInvalido",
                "mensagem": "O e-mail do contato não está num formato válido.",
                "campo": "contatos[0].email"
              }
            ]
            """);
    }

    [Fact]
    [Trait("CA", "CA-504")]
    public async Task O_nome_curto_e_o_email_invalido_sao_recusados_juntos_nessa_ordem_e_nada_e_gravado()
    {
        string token = api.MontarToken();

        using HttpResponseMessage resposta =
            await EnviarAsync(HttpMethod.Post, Rota, token, """{"tipo": "Fisica", "nome": "Al", "email": "ana.empresa.com"}""");

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest, """
            [
              {"codigo": "Pessoa.Nome.TamanhoMinimo", "mensagem": "O nome ou razão social tem no mínimo 3 caracteres.", "campo": "nome"},
              {"codigo": "Pessoa.Email.FormatoInvalido", "mensagem": "O e-mail não está num formato válido.", "campo": "email"}
            ]
            """);
        Assert.Equal(0, await QuantidadeAsync(token));
    }

    [Fact]
    [Trait("CA", "CA-505")]
    public async Task O_email_sem_ponto_no_dominio_e_com_espaco_tem_um_unico_motivo()
    {
        using HttpResponseMessage resposta = await EnviarAsync(
            HttpMethod.Post, Rota, api.MontarToken(), """{"tipo": "Fisica", "nome": "Ana Silva", "email": "ana silva@empresa"}""");

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest,
            """[{"codigo": "Pessoa.Email.FormatoInvalido", "mensagem": "O e-mail não está num formato válido.", "campo": "email"}]""");
    }

    [Fact]
    [Trait("CA", "CA-506")]
    public async Task O_nome_curto_e_o_email_de_outra_pessoa_sao_recusados_juntos_nessa_ordem_e_nada_e_gravado()
    {
        string token = api.MontarToken();
        await CadastrarAsync(token, """{"tipo": "Fisica", "nome": "Ana Silva", "email": "ana@empresa.com"}""");

        using HttpResponseMessage resposta =
            await EnviarAsync(HttpMethod.Post, Rota, token, """{"tipo": "Fisica", "nome": "Al", "email": "ana@empresa.com"}""");

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest, """
            [
              {"codigo": "Pessoa.Nome.TamanhoMinimo", "mensagem": "O nome ou razão social tem no mínimo 3 caracteres.", "campo": "nome"},
              {"codigo": "Pessoa.Email.JaCadastrado", "mensagem": "O e-mail já pertence a outra pessoa.", "campo": "email"}
            ]
            """);
        Assert.Equal(1, await QuantidadeAsync(token));
    }

    [Fact]
    [Trait("CA", "CA-101")]
    public async Task O_prazo_de_entrega_com_fracao_e_recusado_com_o_campo() =>
        await AssertValorInvalidoNoCadastroAsync("\"fornecedor\": {\"prazoEntregaDias\": 2.5}", "fornecedor.prazoEntregaDias");

    [Fact]
    [Trait("CA", "CA-102")]
    public async Task O_prazo_de_entrega_acima_do_maior_inteiro_e_recusado_com_o_campo() =>
        await AssertValorInvalidoNoCadastroAsync(
            "\"fornecedor\": {\"prazoEntregaDias\": 2147483648}", "fornecedor.prazoEntregaDias");

    [Fact]
    [Trait("CA", "CA-151")]
    public async Task A_data_de_admissao_inexistente_e_recusada_com_o_campo() =>
        await AssertValorInvalidoNoCadastroAsync("\"colaborador\": {\"dataAdmissao\": \"2026-02-30\"}", "colaborador.dataAdmissao");

    [Theory]
    [InlineData("situacao")]
    [InlineData("isentoInscricaoEstadual")]
    public async Task O_null_num_campo_sem_nao_informado_no_tipo_e_recusado_com_o_campo(string campo) =>
        await AssertValorInvalidoNoCadastroAsync($"\"{campo}\": null", campo);

    [Fact]
    [Trait("CA", "CA-431")]
    public async Task O_cadastro_sem_a_empresa_grava_a_pessoa_na_empresa_do_token()
    {
        string token = api.MontarToken();

        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);

        await ConsultarAsync(token, id);
        using HttpResponseMessage daOutraEmpresa = await EnviarAsync(HttpMethod.Get, $"{Rota}/{id}", api.MontarToken());
        await AssertNaoEncontradaAsync(daOutraEmpresa);
    }

    [Fact]
    [Trait("CA", "CA-432")]
    public async Task A_empresa_enviada_no_corpo_e_no_cabecalho_e_ignorada_e_a_pessoa_fica_na_empresa_do_token()
    {
        string tokenDaEmpresaA = api.MontarToken();
        Guid empresaB = Guid.CreateVersion7();
        string tokenDaEmpresaB = TokenDaEmpresa(empresaB);

        using HttpRequestMessage requisicao = new(HttpMethod.Post, Rota);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenDaEmpresaA);
        requisicao.Headers.Add("X-Tenant-Id", empresaB.ToString());
        requisicao.Content = new StringContent($$"""
            {"tipo": "Fisica", "nome": "Maria Silva", "email": "maria@exemplo.com.br", "tenantId": "{{empresaB}}", "empresaId": "{{empresaB}}"}
            """, Encoding.UTF8, "application/json");
        using HttpResponseMessage cadastro = await _cliente.SendAsync(requisicao, Cancelamento);

        Assert.Equal(HttpStatusCode.Created, cadastro.StatusCode);
        Guid id = (await CorpoAsync(cadastro))["id"]!.GetValue<Guid>();
        await ConsultarAsync(tokenDaEmpresaA, id);
        using HttpResponseMessage daEmpresaB = await EnviarAsync(HttpMethod.Get, $"{Rota}/{id}", tokenDaEmpresaB);
        await AssertNaoEncontradaAsync(daEmpresaB);
        Assert.Equal(0, await QuantidadeAsync(tokenDaEmpresaB));
    }

    [Fact]
    [Trait("CA", "CA-61")]
    public async Task O_CNPJ_de_outra_pessoa_da_mesma_empresa_e_recusado_com_ou_sem_mascara()
    {
        string token = api.MontarToken();
        await CadastrarAsync(token, """
            {"tipo": "Juridica", "nome": "Comercial Exemplo Ltda", "email": "a@exemplo.com.br", "documento": "12.345.678/0001-90"}
            """);

        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Post, Rota, token, """
            {"tipo": "Juridica", "nome": "Outra Comercial Ltda", "email": "b@exemplo.com.br", "documento": "12345678000190"}
            """);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest,
            """[{"codigo": "Pessoa.Documento.JaCadastrado", "mensagem": "O CNPJ já pertence a outra pessoa.", "campo": "documento"}]""");
        Assert.Equal(1, await QuantidadeAsync(token));
    }

    [Fact]
    [Trait("CA", "CA-62")]
    public async Task O_CNPJ_de_uma_pessoa_de_outra_empresa_e_aceito()
    {
        const string comOCnpj = """
            {"tipo": "Juridica", "nome": "Comercial Exemplo Ltda", "email": "a@exemplo.com.br", "documento": "12345678000190"}
            """;
        await CadastrarAsync(api.MontarToken(), comOCnpj);

        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Post, Rota, api.MontarToken(), comOCnpj);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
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

    // Pessoa física válida com o trecho dado, que traz o valor que o tipo do campo não representa (ADR 0006, seção 4).
    private async Task AssertValorInvalidoNoCadastroAsync(string trecho, string campo)
    {
        string token = api.MontarToken();

        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Post, Rota, token, $$"""
            {"tipo": "Fisica", "nome": "Maria Silva", "email": "maria@exemplo.com.br", {{trecho}}}
            """);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest,
            $$"""[{"codigo": "Requisicao.ValorInvalido", "mensagem": "O valor informado não é válido para este campo.", "campo": "{{campo}}"}]""");
        Assert.Equal(0, await QuantidadeAsync(token));
    }

    private async Task<int> QuantidadeAsync(string token)
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Get, $"/{PreparacaoDePessoas.Rota}/quantidade", token);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return (await CorpoAsync(resposta)).GetValue<int>();
    }

    private string TokenDaEmpresa(Guid empresa) => api.MontarToken(claims: new Dictionary<string, object>
    {
        [ClaimsDoToken.Usuario] = Guid.CreateVersion7().ToString(),
        [ClaimsDoToken.Empresa] = empresa.ToString(),
    });
}
