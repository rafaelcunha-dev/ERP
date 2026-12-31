using System.Net;
using System.Text.Json.Nodes;
using ERP.Pessoas.Application.Listagem;

namespace ERP.Api.Tests;

/// <summary>
/// Listagem pela Api (passo 7 da atividade 6.8): os parâmetros e as páginas (CA-E06-12), os dados brutos do item (CA-E06-13), só os
/// nomes das opções nos filtros (CA-E06-27), a listagem isolada por empresa (TESTE-03) e a pessoa excluída definitivamente fora da
/// listagem e da busca (CA-443). Filtro, busca e ordem são provados no LocalDB, e a regra da página, na Application.
/// </summary>
public partial class PessoasEndpointsTests
{
    private const int TamanhoDaPagina = ListarPessoasHandler.TamanhoDaPagina;

    // CA-E06-12: parâmetros e páginas (D13 e D14 da atividade 6.1).

    [Fact]
    public async Task Sem_parametros_vem_a_primeira_pagina_com_os_totais()
    {
        string token = api.MontarToken();
        await CadastrarVariasAsync(token, "Pessoa", 25);

        JsonNode pagina = await ListarComSucessoAsync(token, "");

        AssertPagina(pagina, itens: TamanhoDaPagina, numero: 1, totalPaginas: 3, totalItens: 25);
    }

    [Fact]
    public async Task A_pagina_alem_da_ultima_devolve_a_ultima_com_o_numero_dela()
    {
        string token = api.MontarToken();
        await CadastrarVariasAsync(token, "Pessoa", 25);

        JsonNode pagina = await ListarComSucessoAsync(token, "?pagina=7");

        AssertPagina(pagina, itens: 5, numero: 3, totalPaginas: 3, totalItens: 25);
    }

    [Fact]
    public async Task O_parametro_tamanho_e_ignorado()
    {
        string token = api.MontarToken();
        await CadastrarVariasAsync(token, "Pessoa", 25);

        JsonNode pagina = await ListarComSucessoAsync(token, "?tamanho=50");

        AssertPagina(pagina, itens: TamanhoDaPagina, numero: 1, totalPaginas: 3, totalItens: 25);
    }

    [Fact]
    public async Task A_busca_sem_resultados_vem_vazia_na_pagina_1_sem_paginas()
    {
        string token = api.MontarToken();
        await CadastrarVariasAsync(token, "Pessoa", 3);

        JsonNode pagina = await ListarComSucessoAsync(token, "?busca=inexistente");

        AssertPagina(pagina, itens: 0, numero: 1, totalPaginas: 0, totalItens: 0);
    }

    [Theory]
    [InlineData("?situacao=Fantasma", "Pessoa.Listagem.Situacao.Invalida", "A situação deve ser Todas, Ativas, Bloqueadas ou Excluidas.", "situacao")]
    [InlineData("?pagina=0", "Pessoa.Listagem.Pagina.Invalida", "A página deve ser 1 ou maior.", "pagina")]
    public async Task O_parametro_fora_das_regras_e_recusado_no_formato_unico(
        string parametros, string codigo, string mensagem, string campo)
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Get, Rota + parametros, api.MontarToken());

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest,
            $$"""[{"codigo": "{{codigo}}", "mensagem": "{{mensagem}}", "campo": "{{campo}}"}]""");
    }

    [Fact]
    public async Task A_pagina_que_nao_e_numero_e_recusada_pela_leitura()
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Get, $"{Rota}?pagina=abc", api.MontarToken());

        AssertErros(resposta.StatusCode, await CorpoAsync(resposta), HttpStatusCode.BadRequest,
            """[{"codigo": "Requisicao.ValorInvalido", "mensagem": "O valor informado não é válido para este campo.", "campo": "pagina"}]""");
    }

    // CA-E06-13: dados brutos do item (D15 da atividade 6.1), sem campo de empresa.

    [Fact]
    public async Task O_item_da_pessoa_bloqueada_e_excluida_traz_os_dados_brutos()
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, """
            {
              "tipo": "Fisica", "nome": "Maria Silva", "email": "maria@exemplo.com.br", "documento": "123.456.789-09",
              "celular": "(98) 99999-1234", "telefone": "(98) 3222-1234", "situacao": "Bloqueada"
            }
            """);
        await ExcluirAsync(token, id);

        JsonNode pagina = await ListarComSucessoAsync(token, "?situacao=Excluidas");

        JsonNode esperado = JsonNode.Parse($$"""
            {
              "id": "{{id}}", "tipo": "Fisica", "nome": "Maria Silva", "nomeFantasia": null, "documento": "12345678909",
              "celular": "98999991234", "telefone": "9832221234", "email": "maria@exemplo.com.br",
              "situacao": "Bloqueada", "excluida": true
            }
            """)!;
        JsonNode item = Assert.Single(pagina["itens"]!.AsArray())!;
        Assert.True(JsonNode.DeepEquals(esperado, item), item.ToJsonString());
        Assert.DoesNotContain(NomesDasPropriedades(pagina), EhDeEmpresa);
    }

    // CA-E06-27: só os nomes das opções nos filtros (D1 e D8 da atividade 6.8).

    [Theory]
    [InlineData("?situacao=1", "situacao")]
    [InlineData("?situacao=Ativas,Bloqueadas", "situacao")]
    [InlineData("?papel=Gerente", "papel")]
    public async Task O_filtro_fora_das_opcoes_e_recusado_com_o_campo(string parametros, string campo)
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Get, Rota + parametros, api.MontarToken());

        JsonNode corpo = await CorpoAsync(resposta);
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal(campo, Assert.Single(corpo["erros"]!.AsArray())!["campo"]!.GetValue<string>());
    }

    [Fact]
    public async Task Os_filtros_aceitam_o_nome_sem_diferenca_de_maiusculas()
    {
        string token = api.MontarToken();
        await CadastrarAsync(token, """{"tipo": "Fisica", "nome": "Ana Cliente", "email": "ana@exemplo.com.br", "cliente": {}}""");
        await CadastrarAsync(token, """{"tipo": "Fisica", "nome": "Bia Sem Papel", "email": "bia@exemplo.com.br"}""");

        JsonNode minusculas = await ListarComSucessoAsync(token, "?situacao=ativas&papel=cliente");
        JsonNode nomes = await ListarComSucessoAsync(token, "?situacao=Ativas&papel=Cliente");

        Assert.True(JsonNode.DeepEquals(nomes, minusculas), minusculas.ToJsonString());
        Assert.Equal("Ana Cliente", Assert.Single(nomes["itens"]!.AsArray())!["nome"]!.GetValue<string>());
    }

    // TESTE-03: a listagem da empresa B, com e sem filtros, em todas as páginas, não traz nada da empresa A, e os totais são só de B.

    [Theory]
    [InlineData("")]
    [InlineData("?busca=comum")]
    [InlineData("?papel=Cliente")]
    [InlineData("?situacao=Todas&papel=Cliente&busca=comum")]
    public async Task A_listagem_so_traz_a_empresa_do_token_em_todas_as_paginas(string parametros)
    {
        string tokenDeA = api.MontarToken();
        string tokenDeB = api.MontarToken();
        await CadastrarVariasAsync(tokenDeA, "Comum A", 15, cliente: true);
        HashSet<Guid> idsDeB = [.. await CadastrarVariasAsync(tokenDeB, "Comum B", 12, cliente: true)];

        List<Guid> lidos = [];
        string separador = parametros.Length == 0 ? "?" : "&";
        for (int numero = 1; numero <= 2; numero++)
        {
            JsonNode pagina = await ListarComSucessoAsync(tokenDeB, $"{parametros}{separador}pagina={numero}");
            AssertPagina(pagina, itens: numero == 1 ? TamanhoDaPagina : 2, numero: numero, totalPaginas: 2, totalItens: 12);
            lidos.AddRange(pagina["itens"]!.AsArray().Select(item => item!["id"]!.GetValue<Guid>()));
        }

        Assert.Equal(idsDeB.Order(), lidos.Order());
    }

    [Fact]
    public async Task As_excluidas_de_outra_empresa_nao_aparecem()
    {
        string tokenDeA = api.MontarToken();
        Guid daA = Assert.Single(await CadastrarVariasAsync(tokenDeA, "Excluída de A", 1));
        await ExcluirAsync(tokenDeA, daA);

        JsonNode pagina = await ListarComSucessoAsync(api.MontarToken(), "?situacao=Excluidas");

        AssertPagina(pagina, itens: 0, numero: 1, totalPaginas: 0, totalItens: 0);
    }

    // CA-443, parte da listagem e da busca (a da consulta é da atividade 6.6): nada da pessoa excluída definitivamente.

    [Theory]
    [Trait("CA", "CA-443")]
    [InlineData("Todas")]
    [InlineData("Ativas")]
    [InlineData("Bloqueadas")]
    [InlineData("Excluidas")]
    public async Task A_pessoa_excluida_definitivamente_nao_aparece_na_listagem_nem_na_busca(string situacao)
    {
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(token, """
            {
              "tipo": "Fisica", "nome": "Maria Silva", "email": "maria@exemplo.com.br", "documento": "12345678909", "cliente": {},
              "enderecos": [
                {
                  "nomeLocal": "Casa", "cep": "01001-000", "logradouro": "Praça da Sé", "numero": "100",
                  "bairro": "Sé", "cidade": "São Paulo", "uf": "SP", "principal": true
                }
              ],
              "contatos": [ { "nome": "Ana Souza", "email": "ana@exemplo.com.br" } ]
            }
            """);
        await ExcluirAsync(token, id);
        using (HttpResponseMessage definitiva = await ExcluirDefinitivamenteAsync(token, id))
        {
            Assert.Equal(HttpStatusCode.NoContent, definitiva.StatusCode);
        }

        foreach (string busca in (string[])["", "maria", "12345678909"])
        {
            JsonNode pagina = await ListarComSucessoAsync(token, $"?situacao={situacao}&busca={busca}");

            AssertPagina(pagina, itens: 0, numero: 1, totalPaginas: 0, totalItens: 0);
        }
    }

    // Pessoas físicas com o prefixo e um número de dois dígitos no nome, e-mails distintos; devolve os ids, na ordem do cadastro.
    private async Task<List<Guid>> CadastrarVariasAsync(string token, string prefixo, int quantidade, bool cliente = false)
    {
        string papel = cliente ? """, "cliente": {}""" : "";
        List<Guid> ids = [];
        for (int numero = 1; numero <= quantidade; numero++)
        {
            ids.Add(await CadastrarAsync(token, $$"""
                {"tipo": "Fisica", "nome": "{{prefixo}} {{numero:D2}}", "email": "{{Guid.CreateVersion7():N}}@exemplo.com.br"{{papel}}}
                """));
        }

        return ids;
    }

    private async Task<JsonNode> ListarComSucessoAsync(string token, string parametros)
    {
        using HttpResponseMessage resposta = await EnviarAsync(HttpMethod.Get, Rota + parametros, token);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await CorpoAsync(resposta);
    }

    private static void AssertPagina(JsonNode pagina, int itens, int numero, int totalPaginas, int totalItens)
    {
        Assert.Equal(itens, pagina["itens"]!.AsArray().Count);
        Assert.Equal(
            (numero, totalPaginas, totalItens),
            (pagina["pagina"]!.GetValue<int>(), pagina["totalPaginas"]!.GetValue<int>(), pagina["totalItens"]!.GetValue<int>()));
    }
}
