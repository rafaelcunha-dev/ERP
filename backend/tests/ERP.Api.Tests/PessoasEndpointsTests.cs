using System.Globalization;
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
/// Alteração (passos 5a e 5b da atividade 6.5): a presença dos campos (CA-E06-03), a comparação (CA-E06-07), a versão (CA-E06-09),
/// a parte de outra pessoa (CA-E06-08), o TESTE-02 e o TESTE-04 da alteração, as recusas reunidas e o conflito de edição.
/// Ciclo de vida (parte 7a da D10 da atividade 6.6): a exclusão, a restauração, a exclusão definitiva e a consulta prévia, com os
/// códigos e as respostas da D10 e da D11 da atividade 6.1 (CA-E06-10 e CA-E06-11); na parte 7b, o TESTE-02 nas quatro operações,
/// os valores em uso na restauração e a alteração aberta antes da exclusão.
/// Foto da pessoa (passo 5 da atividade 6.7): em PessoasEndpointsTests.Foto.cs, com os mesmos auxiliares (D27).
/// Cada teste usa uma empresa nova, pelo token: os dados de um não aparecem no outro.
/// </summary>
public partial class PessoasEndpointsTests(ApiDeTeste api)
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

    /// <summary>Recusa da alteração gravada por outra operação depois da leitura (RNF-03).</summary>
    private const string ConflitoDeEdicao =
        """[{"codigo": "Pessoa.ConflitoDeEdicao", "mensagem": "A pessoa foi alterada por outro usuário e precisa ser aberta de novo."}]""";

    /// <summary>Pessoa vendedora sem clientes (CA-362, CA-368 e CA-369).</summary>
    private const string Vendedor =
        """{"tipo": "Fisica", "nome": "Bruno Costa", "email": "bruno@exemplo.com.br", "vendedor": {"codigo": "V1"}}""";

    /// <summary>Recusa da exclusão definitiva e da consulta prévia da pessoa não excluída (RN-28 e D11 da atividade 6.1).</summary>
    private const string NaoExcluidaNaExclusaoDefinitiva =
        """[{"codigo": "Pessoa.ExclusaoDefinitiva.NaoExcluida", "mensagem": "A pessoa precisa ser excluída antes."}]""";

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
        await ExcluirAsync(token, id);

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
        await ExcluirAsync(tokenDaOutraEmpresa, id);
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
        await ExcluirAsync(token, id);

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

    // CA-E06-28: o item nulo é um valor que o tipo do item não aceita, com um erro por item, na ordem das listas (D4 da 6.11).
    [Theory]
    [InlineData("\"enderecos\": [null]", """["enderecos[0]"]""")]
    [InlineData("\"contatos\": [{\"nome\": \"Ana Souza\", \"email\": \"ana@exemplo.com.br\"}, null]", """["contatos[1]"]""")]
    [InlineData("\"enderecos\": [null], \"contatos\": [null, null]", """["enderecos[0]", "contatos[0]", "contatos[1]"]""")]
    public async Task O_item_nulo_numa_lista_do_cadastro_e_recusado_com_a_posicao_e_nada_e_gravado(string trecho, string campos)
    {
        string token = api.MontarToken();

        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Post, Rota, token, $$"""
            {"tipo": "Fisica", "nome": "Maria Silva", "email": "maria@exemplo.com.br", {{trecho}}}
            """);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest, ValoresInvalidos(campos));
        Assert.Equal(0, await QuantidadeAsync(token));
    }

    [Fact]
    public async Task O_item_nulo_numa_lista_da_alteracao_e_recusado_com_a_posicao_e_a_pessoa_nao_muda()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);
        JsonNode antes = await ConsultarAsync(token, id);
        JsonNode corpo = antes.DeepClone();
        corpo["enderecos"]!.AsArray().Add(null);

        using HttpResponseMessage resposta = await AlterarAsync(token, id, corpo);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest, ValoresInvalidos("""["enderecos[1]"]"""));
        Assert.True(JsonNode.DeepEquals(antes, await ConsultarAsync(token, id)));
    }

    // CA-E06-28, última cláusula: a lista nula e a vazia valem "nenhum item" (D20 da 6.5), no cadastro e na alteração.
    [Fact]
    public async Task A_lista_nula_e_a_vazia_valem_nenhum_item_no_cadastro_e_na_alteracao()
    {
        string token = api.MontarToken();
        Guid semItens = await CadastrarAsync(token,
            """{"tipo": "Fisica", "nome": "Maria Silva", "email": "maria@exemplo.com.br", "enderecos": null, "contatos": []}""");
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);
        JsonNode corpo = (await ConsultarAsync(token, id)).DeepClone();
        corpo["enderecos"] = new JsonArray();
        corpo["contatos"] = null;

        using HttpResponseMessage resposta = await AlterarAsync(token, id, corpo);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        foreach (JsonNode pessoa in (JsonNode[])[await ConsultarAsync(token, semItens), await ConsultarAsync(token, id)])
        {
            Assert.Empty(pessoa["enderecos"]!.AsArray());
            Assert.Empty(pessoa["contatos"]!.AsArray());
        }
    }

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

    // Alteração pela Api (passo 5a da atividade 6.5): o corpo é o da consulta, editado como a interface faria.

    [Fact]
    public async Task A_alteracao_devolvida_como_veio_da_consulta_responde_200_com_a_versao_nova()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);
        JsonNode corpo = await ConsultarAsync(token, id);
        string versaoAnterior = corpo["versao"]!.GetValue<string>();
        corpo["nome"] = "Comercial Exemplo Renomeada Ltda";

        using HttpResponseMessage resposta = await AlterarAsync(token, id, corpo);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        JsonNode alterada = await CorpoAsync(resposta);
        Assert.Equal("Comercial Exemplo Renomeada Ltda", alterada["nome"]!.GetValue<string>());
        Assert.NotEqual(versaoAnterior, alterada["versao"]!.GetValue<string>());
        Assert.True(JsonNode.DeepEquals(alterada, await ConsultarAsync(token, id)));
    }

    [Fact]
    public async Task A_alteracao_compara_os_enderecos_os_contatos_e_os_papeis()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, """
            {
              "tipo": "Juridica", "nome": "Comercial Exemplo Ltda", "email": "contato@exemplo.com.br",
              "cliente": { "limiteCredito": 1500.00 }, "fornecedor": { "prazoEntregaDias": 7 },
              "enderecos": [
                {
                  "nomeLocal": "Matriz", "cep": "01001-000", "logradouro": "Praça da Sé", "numero": "100",
                  "bairro": "Sé", "cidade": "São Paulo", "uf": "SP", "principal": true
                },
                {
                  "nomeLocal": "Depósito", "cep": "01002-000", "logradouro": "Rua Direita", "numero": "20",
                  "bairro": "Sé", "cidade": "São Paulo", "uf": "SP"
                }
              ],
              "contatos": [ { "nome": "Ana Souza", "email": "ana@exemplo.com.br" } ]
            }
            """);
        JsonNode corpo = await ConsultarAsync(token, id);
        JsonNode primeiro = corpo["enderecos"]![0]!.DeepClone();
        Guid idDoPrimeiro = primeiro["id"]!.GetValue<Guid>();
        primeiro["numero"] = "200";
        JsonNode novo = primeiro.DeepClone();
        novo["id"] = null;
        novo["nomeLocal"] = "Entrega";
        novo["principal"] = false;
        corpo["enderecos"] = new JsonArray(primeiro, novo);
        corpo["contatos"] = new JsonArray();
        corpo["fornecedor"] = null;

        using HttpResponseMessage resposta = await AlterarAsync(token, id, corpo);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        JsonNode alterada = await CorpoAsync(resposta);
        JsonArray enderecos = alterada["enderecos"]!.AsArray();
        Assert.Equal(2, enderecos.Count);
        JsonNode alterado = Assert.Single(enderecos, e => e!["id"]!.GetValue<Guid>() == idDoPrimeiro)!;
        Assert.Equal("200", alterado["numero"]!.GetValue<string>());
        JsonNode incluido = Assert.Single(enderecos, e => e!["id"]!.GetValue<Guid>() != idDoPrimeiro)!;
        Assert.Equal("Entrega", incluido["nomeLocal"]!.GetValue<string>());
        Assert.NotEqual(Guid.Empty, incluido["id"]!.GetValue<Guid>());
        Assert.Empty(alterada["contatos"]!.AsArray());
        Assert.Null(alterada["fornecedor"]);
        Assert.Equal(7, alterada["papeisRetirados"]!["fornecedor"]!["prazoEntregaDias"]!.GetValue<int>());
        Assert.NotEqual(corpo["versao"]!.GetValue<string>(), alterada["versao"]!.GetValue<string>());

        alterada["fornecedor"] = JsonNode.Parse("""
            { "prazoEntregaDias": 10, "pedidoMinimo": 0, "fretePadrao": "Nenhum", "chavePix": null }
            """);
        using HttpResponseMessage reinclusao = await AlterarAsync(token, id, alterada);

        Assert.Equal(HttpStatusCode.OK, reinclusao.StatusCode);
        JsonNode reincluida = await CorpoAsync(reinclusao);
        Assert.Equal(10, reincluida["fornecedor"]!["prazoEntregaDias"]!.GetValue<int>());
        Assert.Null(reincluida["papeisRetirados"]!["fornecedor"]);
        Assert.NotEqual(alterada["versao"]!.GetValue<string>(), reincluida["versao"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_segunda_alteracao_com_a_mesma_versao_responde_409()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);
        JsonNode corpo = await ConsultarAsync(token, id);
        corpo["nome"] = "Primeira Alteração Ltda";
        using HttpResponseMessage primeira = await AlterarAsync(token, id, corpo);
        Assert.Equal(HttpStatusCode.OK, primeira.StatusCode);
        JsonNode gravada = await CorpoAsync(primeira);
        corpo["nome"] = "Segunda Alteração Ltda";

        using HttpResponseMessage segunda = await AlterarAsync(token, id, corpo);

        JsonNode recusa = await CorpoAsync(segunda);
        AssertErros(segunda.StatusCode, recusa, HttpStatusCode.Conflict, """
            [{"codigo": "Pessoa.ConflitoDeEdicao", "mensagem": "A pessoa foi alterada por outro usuário e precisa ser aberta de novo."}]
            """);
        Assert.Equal("application/problem+json", segunda.Content.Headers.ContentType?.MediaType);
        Assert.True(JsonNode.DeepEquals(gravada, await ConsultarAsync(token, id)));
    }

    [Fact]
    public async Task A_versao_que_nao_e_Base64_responde_400_no_campo_versao()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);
        JsonNode antes = await ConsultarAsync(token, id);
        JsonNode corpo = antes.DeepClone();
        corpo["versao"] = "não é Base64";

        using HttpResponseMessage resposta = await AlterarAsync(token, id, corpo);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest,
            """[{"codigo": "Pessoa.Versao.Invalida", "mensagem": "A versão da pessoa não é válida.", "campo": "versao"}]""");
        Assert.True(JsonNode.DeepEquals(antes, await ConsultarAsync(token, id)));
    }

    // CA-E06-29: o vazio, os espaços e o null chegam à regra da versão, como o texto que não é Base64 (D7 da atividade 6.11).
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task A_versao_vazia_ou_nula_responde_400_com_a_versao_invalida(string? versao)
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);
        JsonNode antes = await ConsultarAsync(token, id);
        JsonNode corpo = antes.DeepClone();
        corpo["versao"] = versao;

        using HttpResponseMessage resposta = await AlterarAsync(token, id, corpo);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest,
            """[{"codigo": "Pessoa.Versao.Invalida", "mensagem": "A versão da pessoa não é válida.", "campo": "versao"}]""");
        Assert.True(JsonNode.DeepEquals(antes, await ConsultarAsync(token, id)));
    }

    [Theory]
    [InlineData("situacao")]
    [InlineData("versao")]
    [InlineData("cliente.limiteCredito")]
    [InlineData("enderecos[0].id")]
    public async Task O_campo_ausente_na_alteracao_responde_400_com_o_caminho(string campo)
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);
        JsonNode antes = await ConsultarAsync(token, id);

        using HttpResponseMessage resposta = await AlterarAsync(token, id, SemOCampo(antes.DeepClone(), campo));

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest,
            $$"""[{"codigo": "Requisicao.CampoObrigatorio", "mensagem": "O campo é obrigatório.", "campo": "{{campo}}"}]""");
        Assert.True(JsonNode.DeepEquals(antes, await ConsultarAsync(token, id)));
    }

    [Fact]
    public async Task A_alteracao_de_id_que_nao_e_um_Guid_responde_400_com_o_campo_id()
    {
        string token = api.MontarToken();
        JsonNode corpo = await ConsultarAsync(token, await CadastrarAsync(token, PessoaJuridicaCliente));

        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Put, $"{Rota}/abc", token, corpo.ToJsonString());

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest,
            """[{"codigo": "Requisicao.ValorInvalido", "mensagem": "O valor informado não é válido para este campo.", "campo": "id"}]""");
    }

    // Recusas, isolamento e conflito da alteração (passo 5b da atividade 6.5): nada gravado é a consulta igual à de antes, com a
    // mesma versão.

    [Fact]
    public async Task O_endereco_de_outra_pessoa_e_recusado_no_campo_do_item_e_nada_e_gravado()
    {
        string token = api.MontarToken();
        Guid idDeA = await CadastrarAsync(token, PessoaJuridicaCliente);
        Guid idDeB = await CadastrarAsync(token, """
            {
              "tipo": "Fisica", "nome": "Bruno Costa", "email": "bruno@exemplo.com.br",
              "enderecos": [
                {
                  "nomeLocal": "Casa", "cep": "01002-000", "logradouro": "Rua Direita", "numero": "20",
                  "bairro": "Sé", "cidade": "São Paulo", "uf": "SP", "principal": true
                }
              ]
            }
            """);
        JsonNode aAntes = await ConsultarAsync(token, idDeA);
        JsonNode bAntes = await ConsultarAsync(token, idDeB);
        JsonNode corpo = aAntes.DeepClone();
        corpo["enderecos"]![0]!["id"] = bAntes["enderecos"]![0]!["id"]!.GetValue<Guid>();

        using HttpResponseMessage resposta = await AlterarAsync(token, idDeA, corpo);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest,
            """[{"codigo": "Endereco.NaoEncontrado", "mensagem": "O endereço não foi encontrado.", "campo": "enderecos[0]"}]""");
        Assert.True(JsonNode.DeepEquals(aAntes, await ConsultarAsync(token, idDeA)));
        Assert.True(JsonNode.DeepEquals(bAntes, await ConsultarAsync(token, idDeB)));
    }

    [Fact]
    [Trait("CA", "CA-255")]
    public async Task A_alteracao_da_pessoa_de_outra_empresa_e_recusada_como_a_inexistente_e_ela_continua_intacta()
    {
        string tokenDaOutraEmpresa = api.MontarToken();
        Guid id = await CadastrarAsync(tokenDaOutraEmpresa, PessoaJuridicaCliente);
        JsonNode antes = await ConsultarAsync(tokenDaOutraEmpresa, id);

        using HttpResponseMessage resposta = await AlterarAsync(api.MontarToken(), id, antes);

        await AssertNaoEncontradaAsync(resposta);
        Assert.True(JsonNode.DeepEquals(antes, await ConsultarAsync(tokenDaOutraEmpresa, id)));
    }

    [Fact]
    [Trait("CA", "CA-256")]
    public async Task A_alteracao_da_pessoa_que_nao_existe_e_recusada_como_nao_encontrada()
    {
        string token = api.MontarToken();
        JsonNode corpo = await ConsultarAsync(token, await CadastrarAsync(token, PessoaJuridicaCliente));

        using HttpResponseMessage resposta = await AlterarAsync(token, Guid.CreateVersion7(), corpo);

        await AssertNaoEncontradaAsync(resposta);
    }

    [Fact]
    [Trait("CA", "CA-435")]
    public async Task A_alteracao_da_pessoa_excluida_de_outra_empresa_e_recusada_como_nao_encontrada()
    {
        string tokenDaOutraEmpresa = api.MontarToken();
        Guid id = await CadastrarAsync(tokenDaOutraEmpresa, PessoaJuridicaCliente);
        await ExcluirAsync(tokenDaOutraEmpresa, id);
        JsonNode antes = await ConsultarAsync(tokenDaOutraEmpresa, id);

        using HttpResponseMessage resposta = await AlterarAsync(api.MontarToken(), id, antes);

        await AssertNaoEncontradaAsync(resposta);
        Assert.True(JsonNode.DeepEquals(antes, await ConsultarAsync(tokenDaOutraEmpresa, id)));
    }

    [Fact]
    [Trait("CA", "CA-433")]
    public async Task A_alteracao_com_a_empresa_no_corpo_e_no_cabecalho_mantem_a_pessoa_na_empresa_do_token()
    {
        string tokenDaEmpresaA = api.MontarToken();
        Guid empresaB = Guid.CreateVersion7();
        string tokenDaEmpresaB = TokenDaEmpresa(empresaB);
        Guid id = await CadastrarAsync(tokenDaEmpresaA, PessoaJuridicaCliente);
        JsonNode corpo = await ConsultarAsync(tokenDaEmpresaA, id);
        corpo["nome"] = "Comercial Exemplo Renomeada Ltda";
        corpo["tenantId"] = empresaB;
        corpo["empresaId"] = empresaB;

        using HttpRequestMessage requisicao = new(HttpMethod.Put, $"{Rota}/{id}");
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenDaEmpresaA);
        requisicao.Headers.Add("X-Tenant-Id", empresaB.ToString());
        requisicao.Content = new StringContent(corpo.ToJsonString(), Encoding.UTF8, "application/json");
        using HttpResponseMessage resposta = await _cliente.SendAsync(requisicao, Cancelamento);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("Comercial Exemplo Renomeada Ltda", (await ConsultarAsync(tokenDaEmpresaA, id))["nome"]!.GetValue<string>());
        using HttpResponseMessage daEmpresaB = await EnviarAsync(HttpMethod.Get, $"{Rota}/{id}", tokenDaEmpresaB);
        await AssertNaoEncontradaAsync(daEmpresaB);
        Assert.Equal(0, await QuantidadeAsync(tokenDaEmpresaB));
    }

    [Fact]
    [Trait("CA", "CA-359")]
    public async Task A_retirada_do_vendedor_com_a_troca_por_vendedor_inativo_e_recusada_inteira()
    {
        string token = api.MontarToken();
        Guid idDeC = await CadastrarAsync(token, """
            {"tipo": "Fisica", "nome": "Carlos Lima", "email": "carlos@exemplo.com.br", "vendedor": {"codigo": "V2", "ativo": false}}
            """);
        Guid idDeB = await CadastrarAsync(token, """
            {"tipo": "Fisica", "nome": "Bruno Costa", "email": "bruno@exemplo.com.br", "cliente": {}, "vendedor": {"codigo": "V1"}}
            """);
        JsonNode corpo = await ConsultarAsync(token, idDeB);
        corpo["cliente"]!["vendedorResponsavelId"] = idDeB;
        using HttpResponseMessage autoindicacao = await AlterarAsync(token, idDeB, corpo);
        Assert.Equal(HttpStatusCode.OK, autoindicacao.StatusCode);
        JsonNode antes = await CorpoAsync(autoindicacao);
        JsonNode troca = antes.DeepClone();
        troca["nome"] = "Bruno Costa Souza"; // Uma mudança aceita sozinha, que também não pode ser gravada.
        troca["vendedor"] = null;
        troca["cliente"]!["vendedorResponsavelId"] = idDeC;

        using HttpResponseMessage resposta = await AlterarAsync(token, idDeB, troca);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest, """
            [
              {
                "codigo": "Cliente.VendedorResponsavel.Inapto",
                "mensagem": "O vendedor responsável deve ser uma pessoa ativa da mesma empresa, com o papel Vendedor ativo.",
                "campo": "cliente.vendedorResponsavelId"
              },
              {
                "codigo": "Vendedor.ClientesVinculados",
                "mensagem": "O vendedor possui clientes vinculados; substitua ou remova o vendedor responsável desses clientes antes.",
                "campo": "vendedor"
              }
            ]
            """);
        JsonNode depois = await ConsultarAsync(token, idDeB);
        Assert.True(JsonNode.DeepEquals(antes, depois));
        Assert.NotNull(depois["vendedor"]);
        Assert.Equal(idDeB, depois["cliente"]!["vendedorResponsavelId"]!.GetValue<Guid>());
    }

    [Fact]
    [Trait("CA", "CA-507")]
    public async Task O_nome_curto_e_o_celular_longo_sao_recusados_juntos_nessa_ordem_e_nada_e_gravado()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaBloqueada);
        JsonNode antes = await ConsultarAsync(token, id);
        JsonNode corpo = antes.DeepClone();
        corpo["nome"] = "Al";
        corpo["celular"] = "1234567890123456";
        // Um papel aceito sozinho, fora dos dados comuns recusados, que também não pode ser gravado.
        corpo["transportadora"] = JsonNode.Parse("""{"contatoResponsavel": "Ana Souza", "siteRastreio": null}""");

        using HttpResponseMessage resposta = await AlterarAsync(token, id, corpo);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest, """
            [
              {"codigo": "Pessoa.Nome.TamanhoMinimo", "mensagem": "O nome ou razão social tem no mínimo 3 caracteres.", "campo": "nome"},
              {"codigo": "Pessoa.Celular.TamanhoMaximo", "mensagem": "O celular tem no máximo 15 caracteres.", "campo": "celular"}
            ]
            """);
        Assert.True(JsonNode.DeepEquals(antes, await ConsultarAsync(token, id)));
    }

    [Fact]
    [Trait("CA", "CA-510")]
    public async Task Os_dois_enderecos_marcados_como_principal_deixam_o_ultimo_como_principal()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, """
            {
              "tipo": "Juridica", "nome": "Comercial Exemplo Ltda", "email": "contato@exemplo.com.br",
              "enderecos": [
                {
                  "nomeLocal": "Matriz", "cep": "01001-000", "logradouro": "Praça da Sé", "numero": "100",
                  "bairro": "Sé", "cidade": "São Paulo", "uf": "SP", "principal": true
                },
                {
                  "nomeLocal": "Depósito", "cep": "01002-000", "logradouro": "Rua Direita", "numero": "20",
                  "bairro": "Sé", "cidade": "São Paulo", "uf": "SP"
                }
              ]
            }
            """);
        JsonNode corpo = await ConsultarAsync(token, id);
        JsonArray enviados = corpo["enderecos"]!.AsArray();
        Guid idDeA = Assert.Single(enviados, e => e!["principal"]!.GetValue<bool>())!["id"]!.GetValue<Guid>();
        Guid idDeB = Assert.Single(enviados, e => !e!["principal"]!.GetValue<bool>())!["id"]!.GetValue<Guid>();
        JsonNode a = enviados.Single(e => e!["id"]!.GetValue<Guid>() == idDeA)!.DeepClone();
        JsonNode b = enviados.Single(e => e!["id"]!.GetValue<Guid>() == idDeB)!.DeepClone();
        b["principal"] = true;
        corpo["enderecos"] = new JsonArray(a, b);

        using HttpResponseMessage resposta = await AlterarAsync(token, id, corpo);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        JsonNode alterada = await CorpoAsync(resposta);
        JsonArray enderecos = alterada["enderecos"]!.AsArray();
        Assert.True(enderecos.Single(e => e!["id"]!.GetValue<Guid>() == idDeB)!["principal"]!.GetValue<bool>());
        Assert.False(enderecos.Single(e => e!["id"]!.GetValue<Guid>() == idDeA)!["principal"]!.GetValue<bool>());
        Assert.True(JsonNode.DeepEquals(alterada, await ConsultarAsync(token, id)));
    }

    [Fact]
    [Trait("CA", "CA-444")]
    [Trait("CA", "CA-445")]
    public async Task A_gravacao_de_Y_depois_da_de_X_e_recusada_e_depois_de_reaberta_e_aceita()
    {
        Guid empresa = Guid.CreateVersion7();
        string usuarioX = TokenDaEmpresa(empresa);
        string usuarioY = TokenDaEmpresa(empresa);
        Guid id = await CadastrarAsync(usuarioX, """
            {"tipo": "Fisica", "nome": "Maria Silva", "email": "maria@exemplo.com.br", "telefone": "(11) 2222-1111"}
            """);
        JsonNode abertaPorX = await ConsultarAsync(usuarioX, id);
        JsonNode abertaPorY = await ConsultarAsync(usuarioY, id);
        string telefoneAnterior = abertaPorY["telefone"]!.GetValue<string>();
        abertaPorX["nome"] = "Maria Souza";
        using HttpResponseMessage gravacaoDeX = await AlterarAsync(usuarioX, id, abertaPorX);
        Assert.Equal(HttpStatusCode.OK, gravacaoDeX.StatusCode);
        JsonNode gravadaPorX = await CorpoAsync(gravacaoDeX);
        abertaPorY["telefone"] = "(11) 3333-4444";

        using HttpResponseMessage gravacaoDeY = await AlterarAsync(usuarioY, id, abertaPorY);

        AssertErros(gravacaoDeY.StatusCode, await CorpoAsync(gravacaoDeY), HttpStatusCode.Conflict, ConflitoDeEdicao);
        JsonNode depoisDaRecusa = await ConsultarAsync(usuarioY, id);
        Assert.True(JsonNode.DeepEquals(gravadaPorX, depoisDaRecusa));
        Assert.Equal("Maria Souza", depoisDaRecusa["nome"]!.GetValue<string>());
        Assert.Equal(telefoneAnterior, depoisDaRecusa["telefone"]!.GetValue<string>());

        JsonNode reabertaPorY = depoisDaRecusa.DeepClone();
        reabertaPorY["telefone"] = "(11) 3333-4444";
        using HttpResponseMessage novaGravacaoDeY = await AlterarAsync(usuarioY, id, reabertaPorY);

        Assert.Equal(HttpStatusCode.OK, novaGravacaoDeY.StatusCode);
        JsonNode final = await ConsultarAsync(usuarioX, id);
        Assert.Equal("Maria Souza", final["nome"]!.GetValue<string>());
        Assert.NotEqual(telefoneAnterior, final["telefone"]!.GetValue<string>());
    }

    [Fact]
    [Trait("CA", "CA-446")]
    public async Task O_endereco_incluido_por_outro_usuario_e_mantido_e_a_alteracao_de_Y_e_recusada()
    {
        Guid empresa = Guid.CreateVersion7();
        string usuarioX = TokenDaEmpresa(empresa);
        string usuarioY = TokenDaEmpresa(empresa);
        Guid id = await CadastrarAsync(usuarioX, PessoaBloqueada);
        JsonNode abertaPorX = await ConsultarAsync(usuarioX, id);
        JsonNode abertaPorY = await ConsultarAsync(usuarioY, id);
        abertaPorX["enderecos"] = new JsonArray(JsonNode.Parse("""
            {
              "id": null, "nomeLocal": "Casa", "cep": "01001-000", "logradouro": "Praça da Sé", "numero": "100",
              "complemento": null, "bairro": "Sé", "cidade": "São Paulo", "uf": "SP", "codigoIbge": null, "principal": true
            }
            """));
        using HttpResponseMessage gravacaoDeX = await AlterarAsync(usuarioX, id, abertaPorX);
        Assert.Equal(HttpStatusCode.OK, gravacaoDeX.StatusCode);
        JsonNode gravadaPorX = await CorpoAsync(gravacaoDeX);
        abertaPorY["nome"] = "Maria Souza";

        using HttpResponseMessage gravacaoDeY = await AlterarAsync(usuarioY, id, abertaPorY);

        AssertErros(gravacaoDeY.StatusCode, await CorpoAsync(gravacaoDeY), HttpStatusCode.Conflict, ConflitoDeEdicao);
        JsonNode depois = await ConsultarAsync(usuarioY, id);
        Assert.True(JsonNode.DeepEquals(gravadaPorX, depois));
        Assert.Single(depois["enderecos"]!.AsArray());
        Assert.Equal("Maria Silva", depois["nome"]!.GetValue<string>());
    }

    // Ciclo de vida pela Api (parte 7a da D10 da atividade 6.6): as rotas da D10 e da D11 da atividade 6.1, sem corpo na
    // requisição, e a resposta de cada operação.

    [Fact]
    [Trait("CA", "CA-297")]
    [Trait("CA", "CA-300")]
    public async Task O_ciclo_de_vida_responde_204_400_200_400_e_204_com_as_recusas_no_formato_unico()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);

        await ExcluirAsync(token, id);
        using HttpResponseMessage exclusaoRepetida = await EnviarAsync(HttpMethod.Delete, $"{Rota}/{id}", token);
        AssertErros(exclusaoRepetida.StatusCode, await CorpoAsync(exclusaoRepetida), HttpStatusCode.BadRequest,
            """[{"codigo": "Pessoa.Exclusao.JaExcluida", "mensagem": "A pessoa já está excluída."}]""");
        Assert.Equal("application/problem+json", exclusaoRepetida.Content.Headers.ContentType?.MediaType);

        using HttpResponseMessage restauracao = await RestaurarAsync(token, id);
        Assert.Equal(HttpStatusCode.OK, restauracao.StatusCode);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""{"avisos": []}"""), await CorpoAsync(restauracao)));
        using HttpResponseMessage restauracaoRepetida = await RestaurarAsync(token, id);
        AssertErros(restauracaoRepetida.StatusCode, await CorpoAsync(restauracaoRepetida), HttpStatusCode.BadRequest,
            """[{"codigo": "Pessoa.Restauracao.NaoExcluida", "mensagem": "A pessoa não está excluída."}]""");
        Assert.Equal("application/problem+json", restauracaoRepetida.Content.Headers.ContentType?.MediaType);

        await ExcluirAsync(token, id);
        using HttpResponseMessage exclusaoDefinitiva = await ExcluirDefinitivamenteAsync(token, id);
        Assert.Equal(HttpStatusCode.NoContent, exclusaoDefinitiva.StatusCode);
    }

    [Fact]
    [Trait("CA", "CA-291")]
    [Trait("CA", "CA-293")]
    public async Task A_exclusao_responde_204_sem_corpo_e_preserva_o_papel_o_endereco_e_o_contato()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);
        JsonNode antes = await ConsultarAsync(token, id);

        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Delete, $"{Rota}/{id}", token);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Empty(await resposta.Content.ReadAsStringAsync(Cancelamento));
        AssertIgualComOutraVersao(antes, await ConsultarAsync(token, id), excluida: true);
    }

    [Fact]
    [Trait("CA", "CA-294")]
    public async Task A_exclusao_da_pessoa_bloqueada_preserva_a_situacao()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaBloqueada);
        JsonNode antes = await ConsultarAsync(token, id);

        await ExcluirAsync(token, id);

        JsonNode depois = await ConsultarAsync(token, id);
        Assert.Equal("Bloqueada", depois["situacao"]!.GetValue<string>());
        AssertIgualComOutraVersao(antes, depois, excluida: true);
    }

    [Fact]
    [Trait("CA", "CA-298")]
    public async Task A_restauracao_responde_200_sem_aviso_e_devolve_a_situacao_o_papel_o_endereco_e_o_contato()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaJuridicaCliente);
        JsonNode antes = await ConsultarAsync(token, id);
        await ExcluirAsync(token, id);

        using HttpResponseMessage resposta = await RestaurarAsync(token, id);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""{"avisos": []}"""), await CorpoAsync(resposta)));
        JsonNode depois = await ConsultarAsync(token, id);
        Assert.Equal("Ativa", depois["situacao"]!.GetValue<string>());
        AssertIgualComOutraVersao(antes, depois, excluida: false);
    }

    [Fact]
    [Trait("CA", "CA-299")]
    public async Task A_restauracao_da_pessoa_bloqueada_a_mantem_bloqueada()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, PessoaBloqueada);
        await ExcluirAsync(token, id);

        using HttpResponseMessage resposta = await RestaurarAsync(token, id);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        JsonNode depois = await ConsultarAsync(token, id);
        Assert.False(depois["excluida"]!.GetValue<bool>());
        Assert.Equal("Bloqueada", depois["situacao"]!.GetValue<string>());
    }

    [Fact]
    [Trait("CA", "CA-362")]
    public async Task A_restauracao_com_o_vendedor_responsavel_excluido_traz_o_aviso_e_desfaz_o_vinculo()
    {
        string token = api.MontarToken();
        (Guid idDeA, Guid idDeB) = await CadastrarClienteDoVendedorAsync(token);
        await ExcluirAsync(token, idDeA);
        await ExcluirAsync(token, idDeB);

        using HttpResponseMessage resposta = await RestaurarAsync(token, idDeA);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""
            {"avisos": [{"codigo": "Cliente.VendedorResponsavel.Desfeito", "mensagem": "O cliente ficou sem vendedor responsável."}]}
            """), await CorpoAsync(resposta)));
        JsonNode a = await ConsultarAsync(token, idDeA);
        Assert.False(a["excluida"]!.GetValue<bool>());
        Assert.Null(a["cliente"]!["vendedorResponsavelId"]);
    }

    [Fact]
    [Trait("CA", "CA-309")]
    [Trait("CA", "CA-443")]
    public async Task A_exclusao_definitiva_responde_204_e_a_pessoa_nao_e_mais_encontrada_nem_restaurada()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, """
            {
              "tipo": "Fisica", "nome": "Maria Silva", "email": "maria@exemplo.com.br", "documento": "123.456.789-09",
              "cliente": {},
              "enderecos": [
                {
                  "nomeLocal": "Casa", "cep": "01001-000", "logradouro": "Praça da Sé", "numero": "100",
                  "bairro": "Sé", "cidade": "São Paulo", "uf": "SP", "principal": true
                }
              ],
              "contatos": [ { "nome": "João Silva", "email": "joao@exemplo.com.br" } ]
            }
            """);
        await ExcluirAsync(token, id);

        using HttpResponseMessage resposta = await ExcluirDefinitivamenteAsync(token, id);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Empty(await resposta.Content.ReadAsStringAsync(Cancelamento));
        using HttpResponseMessage consulta = await EnviarAsync(HttpMethod.Get, $"{Rota}/{id}", token);
        await AssertNaoEncontradaAsync(consulta);
        using HttpResponseMessage restauracao = await RestaurarAsync(token, id);
        await AssertNaoEncontradaAsync(restauracao);
    }

    [Theory]
    [Trait("CA", "CA-311")]
    [InlineData(PessoaJuridicaCliente)]
    [InlineData(PessoaBloqueada)]
    public async Task A_exclusao_definitiva_da_pessoa_nao_excluida_responde_400_e_nada_muda(string pessoa)
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, pessoa);
        JsonNode antes = await ConsultarAsync(token, id);

        using HttpResponseMessage resposta = await ExcluirDefinitivamenteAsync(token, id);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest, NaoExcluidaNaExclusaoDefinitiva);
        Assert.True(JsonNode.DeepEquals(antes, await ConsultarAsync(token, id)));
    }

    [Fact]
    [Trait("CA", "CA-368")]
    public async Task A_consulta_previa_do_vendedor_com_cliente_de_vinculo_guardado_diz_sim_sem_alterar_nada()
    {
        string token = api.MontarToken();
        (Guid idDeA, Guid idDeB) = await CadastrarClienteDoVendedorAsync(token);
        await ExcluirAsync(token, idDeA);
        await ExcluirAsync(token, idDeB);
        JsonNode antesDeA = await ConsultarAsync(token, idDeA);
        JsonNode antesDeB = await ConsultarAsync(token, idDeB);

        using HttpResponseMessage resposta = await ConsultarExclusaoDefinitivaAsync(token, idDeB);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""{"possuiClientesComVinculoGuardado": true}"""), await CorpoAsync(resposta)));
        Assert.True(JsonNode.DeepEquals(antesDeA, await ConsultarAsync(token, idDeA)));
        Assert.True(JsonNode.DeepEquals(antesDeB, await ConsultarAsync(token, idDeB)));
    }

    [Fact]
    [Trait("CA", "CA-369")]
    public async Task A_consulta_previa_do_vendedor_sem_cliente_de_vinculo_guardado_diz_nao_sem_alterar_nada()
    {
        string token = api.MontarToken();
        Guid idDeB = await CadastrarAsync(token, Vendedor);
        await ExcluirAsync(token, idDeB);
        JsonNode antes = await ConsultarAsync(token, idDeB);

        using HttpResponseMessage resposta = await ConsultarExclusaoDefinitivaAsync(token, idDeB);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""{"possuiClientesComVinculoGuardado": false}"""), await CorpoAsync(resposta)));
        Assert.True(JsonNode.DeepEquals(antes, await ConsultarAsync(token, idDeB)));
    }

    [Fact]
    public async Task A_consulta_previa_da_pessoa_nao_excluida_responde_400_como_a_exclusao_definitiva()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, Vendedor);

        using HttpResponseMessage resposta = await ConsultarExclusaoDefinitivaAsync(token, id);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest, NaoExcluidaNaExclusaoDefinitiva);
    }

    // Recusas, isolamento e conflito do ciclo de vida (parte 7b da D10 da atividade 6.6): o TESTE-02 nas quatro operações, com a
    // pessoa de outra empresa excluída ou não, e a inexistente.

    [Theory]
    [Trait("CA", "CA-295")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_exclusao_da_pessoa_de_outra_empresa_e_recusada_como_a_inexistente_e_ela_continua_intacta(bool excluida) =>
        await AssertIsoladaAsync(HttpMethod.Delete, "", excluida);

    [Fact]
    [Trait("CA", "CA-296")]
    public async Task A_exclusao_da_pessoa_que_nao_existe_e_recusada_como_nao_encontrada() =>
        await AssertInexistenteAsync(HttpMethod.Delete, "");

    [Theory]
    [Trait("CA", "CA-307")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_restauracao_da_pessoa_de_outra_empresa_e_recusada_como_a_inexistente_e_ela_continua_intacta(bool excluida) =>
        await AssertIsoladaAsync(HttpMethod.Post, "/restauracao", excluida);

    [Fact]
    [Trait("CA", "CA-308")]
    public async Task A_restauracao_da_pessoa_que_nao_existe_e_recusada_como_nao_encontrada() =>
        await AssertInexistenteAsync(HttpMethod.Post, "/restauracao");

    [Theory]
    [Trait("CA", "CA-312")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_exclusao_definitiva_da_pessoa_de_outra_empresa_e_recusada_como_a_inexistente_e_ela_continua_intacta(
        bool excluida) =>
        await AssertIsoladaAsync(HttpMethod.Post, "/exclusao-definitiva", excluida);

    [Fact]
    [Trait("CA", "CA-313")]
    public async Task A_exclusao_definitiva_da_pessoa_que_nao_existe_e_recusada_como_nao_encontrada() =>
        await AssertInexistenteAsync(HttpMethod.Post, "/exclusao-definitiva");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_consulta_previa_da_pessoa_de_outra_empresa_e_recusada_como_a_inexistente_e_ela_continua_intacta(bool excluida) =>
        await AssertIsoladaAsync(HttpMethod.Get, "/exclusao-definitiva", excluida);

    [Fact]
    public async Task A_consulta_previa_da_pessoa_que_nao_existe_e_recusada_como_nao_encontrada() =>
        await AssertInexistenteAsync(HttpMethod.Get, "/exclusao-definitiva");

    [Fact]
    [Trait("CA", "CA-508")]
    public async Task A_restauracao_com_o_email_e_o_cpf_de_outra_pessoa_e_recusada_com_os_dois_motivos_nessa_ordem()
    {
        string token = api.MontarToken();
        Guid idDeA = await CadastrarAsync(token, """
            {"tipo": "Fisica", "nome": "Ana Souza", "email": "ana@empresa.com", "documento": "123.456.789-09"}
            """);
        await ExcluirAsync(token, idDeA);
        await CadastrarAsync(token, """
            {"tipo": "Fisica", "nome": "Beatriz Lima", "email": "ana@empresa.com", "documento": "123.456.789-09"}
            """);
        JsonNode antes = await ConsultarAsync(token, idDeA);

        using HttpResponseMessage resposta = await RestaurarAsync(token, idDeA);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest, """
            [
              {"codigo": "Pessoa.Email.JaCadastrado", "mensagem": "O e-mail já pertence a outra pessoa.", "campo": "email"},
              {"codigo": "Pessoa.Documento.JaCadastrado", "mensagem": "O CPF já pertence a outra pessoa.", "campo": "documento"}
            ]
            """);
        Assert.True(JsonNode.DeepEquals(antes, await ConsultarAsync(token, idDeA)));
    }

    [Fact]
    [Trait("CA", "CA-447")]
    public async Task A_alteracao_aberta_antes_da_exclusao_por_outro_usuario_e_recusada_e_a_pessoa_continua_excluida()
    {
        Guid empresa = Guid.CreateVersion7();
        string usuarioX = TokenDaEmpresa(empresa);
        string usuarioY = TokenDaEmpresa(empresa);
        Guid id = await CadastrarAsync(usuarioX, PessoaJuridicaCliente);
        JsonNode abertaPorY = await ConsultarAsync(usuarioY, id);
        await ExcluirAsync(usuarioX, id);
        JsonNode excluida = await ConsultarAsync(usuarioX, id);
        abertaPorY["nome"] = "Comercial Alterado Ltda";

        using HttpResponseMessage resposta = await AlterarAsync(usuarioY, id, abertaPorY);

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.Conflict, ConflitoDeEdicao);
        JsonNode depois = await ConsultarAsync(usuarioY, id);
        Assert.True(JsonNode.DeepEquals(excluida, depois));
        Assert.True(depois["excluida"]!.GetValue<bool>());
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

    private async Task<HttpResponseMessage> AlterarAsync(string token, Guid id, JsonNode corpo) =>
        await EnviarAsync(HttpMethod.Put, $"{Rota}/{id}", token, corpo.ToJsonString());

    private async Task ExcluirAsync(string token, Guid id)
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Delete, $"{Rota}/{id}", token);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
    }

    private async Task<HttpResponseMessage> RestaurarAsync(string token, Guid id) =>
        await EnviarAsync(HttpMethod.Post, $"{Rota}/{id}/restauracao", token);

    private async Task<HttpResponseMessage> ExcluirDefinitivamenteAsync(string token, Guid id) =>
        await EnviarAsync(HttpMethod.Post, $"{Rota}/{id}/exclusao-definitiva", token);

    private async Task<HttpResponseMessage> ConsultarExclusaoDefinitivaAsync(string token, Guid id) =>
        await EnviarAsync(HttpMethod.Get, $"{Rota}/{id}/exclusao-definitiva", token);

    // A vendedora B e o cliente A, com B como vendedor responsável, na empresa do token.
    private async Task<(Guid IdDeA, Guid IdDeB)> CadastrarClienteDoVendedorAsync(string token)
    {
        Guid idDeB = await CadastrarAsync(token, Vendedor);
        Guid idDeA = await CadastrarAsync(token, $$$"""
            {"tipo": "Fisica", "nome": "Ana Souza", "email": "ana@exemplo.com.br", "cliente": {"vendedorResponsavelId": "{{{idDeB}}}"}}
            """);
        return (idDeA, idDeB);
    }

    // TESTE-02: a operação pedida com o token de outra empresa recebe o 404 da inexistente, e a pessoa continua igual na sua empresa.
    private async Task AssertIsoladaAsync(HttpMethod metodo, string sufixo, bool excluida)
    {
        string tokenDaOutraEmpresa = api.MontarToken();
        Guid id = await CadastrarAsync(tokenDaOutraEmpresa, PessoaJuridicaCliente);
        if (excluida)
        {
            await ExcluirAsync(tokenDaOutraEmpresa, id);
        }

        JsonNode antes = await ConsultarAsync(tokenDaOutraEmpresa, id);

        using HttpResponseMessage resposta = await EnviarAsync(metodo, $"{Rota}/{id}{sufixo}", api.MontarToken());

        await AssertNaoEncontradaAsync(resposta);
        Assert.True(JsonNode.DeepEquals(antes, await ConsultarAsync(tokenDaOutraEmpresa, id)));
    }

    private async Task AssertInexistenteAsync(HttpMethod metodo, string sufixo)
    {
        using HttpResponseMessage resposta =
            await EnviarAsync(metodo, $"{Rota}/{Guid.CreateVersion7()}{sufixo}", api.MontarToken());

        await AssertNaoEncontradaAsync(resposta);
    }

    // A exclusão e a restauração só mudam a marca de excluída e a versão; o resto da consulta continua igual.
    private static void AssertIgualComOutraVersao(JsonNode antes, JsonNode depois, bool excluida)
    {
        Assert.Equal(excluida, depois["excluida"]!.GetValue<bool>());
        Assert.NotEqual(antes["versao"]!.GetValue<string>(), depois["versao"]!.GetValue<string>());
        JsonNode esperado = antes.DeepClone();
        esperado["excluida"] = excluida;
        esperado["versao"] = depois["versao"]!.GetValue<string>();
        Assert.True(JsonNode.DeepEquals(esperado, depois), depois.ToJsonString());
    }

    // Tira a propriedade do caminho dado ("cliente.limiteCredito", "enderecos[0].id"), para provar a ausência.
    private static JsonNode SemOCampo(JsonNode corpo, string caminho)
    {
        JsonNode pai = corpo;
        string[] partes = caminho.Split('.');
        foreach (string parte in partes[..^1])
        {
            int colchete = parte.IndexOf('[', StringComparison.Ordinal);
            pai = colchete < 0
                ? pai[parte]!
                : pai[parte[..colchete]]![int.Parse(parte[(colchete + 1)..^1], CultureInfo.InvariantCulture)]!;
        }

        Assert.True(pai.AsObject().Remove(partes[^1]), caminho);
        return corpo;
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

    // A lista erros esperada com um Requisicao.ValorInvalido para cada campo, na ordem dada.
    private static string ValoresInvalidos(string campos) => new JsonArray([.. JsonNode.Parse(campos)!.AsArray().Select(campo =>
        (JsonNode)new JsonObject
        {
            ["codigo"] = "Requisicao.ValorInvalido",
            ["mensagem"] = "O valor informado não é válido para este campo.",
            ["campo"] = campo!.GetValue<string>(),
        })]).ToJsonString();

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
