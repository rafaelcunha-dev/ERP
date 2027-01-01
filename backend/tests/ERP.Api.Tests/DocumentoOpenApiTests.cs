using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Api.Tests;

/// <summary>
/// CA-E06-14 e D1 a D7 da atividade 6.9: o documento OpenAPI existe só em desenvolvimento, sem token, com as rotas, o token, a
/// recusa no formato único (ADR 0006), os parâmetros da listagem e o conteúdo da foto. Testes técnicos, sem Trait.
/// </summary>
public class DocumentoOpenApiTests(ApiDeTeste api)
{
    private const string Rota = "/openapi/v1.json";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    // As rotas de Pessoas e da Identidade lidas da tabela de rotas da Api, como no TESTE-01 (D21 da atividade 6.1): uma rota nova
    // entra no teste sem mudança nele.
    [Fact]
    public async Task Em_Development_sem_token_traz_todas_as_rotas_de_Pessoas_e_da_Identidade()
    {
        JsonObject caminhos = (await LerDocumentoAsync())["paths"]!.AsObject();

        List<string> conferidas = [];
        foreach (RouteEndpoint endpoint in api.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>())
        {
            string caminho = "/" + endpoint.RoutePattern.RawText!.TrimStart('/');
            if (!caminho.StartsWith("/api/pessoas", StringComparison.Ordinal)
                && !caminho.StartsWith("/api/identidade/", StringComparison.Ordinal))
            {
                continue;
            }

            foreach (string metodo in endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods)
            {
                Assert.True(caminhos[caminho]?[metodo.ToLowerInvariant()] is not null, $"{metodo} {caminho} fora do documento.");
                conferidas.Add(caminho);
            }
        }

        Assert.Contains(conferidas, c => c.StartsWith("/api/pessoas", StringComparison.Ordinal));
        Assert.Contains(conferidas, c => c.StartsWith("/api/identidade/", StringComparison.Ordinal));
    }

    // D3: o token nas rotas de Pessoas, com o 401 e o 403 sem corpo; as da Identidade, anônimas, sem ele.
    [Fact]
    public async Task Exige_o_token_bearer_nas_rotas_de_Pessoas_e_nao_nas_da_Identidade()
    {
        JsonNode documento = await LerDocumentoAsync();

        JsonNode esquema = documento["components"]!["securitySchemes"]![DocumentoOpenApi.EsquemaDoToken]!;
        Assert.Equal("http", (string?)esquema["type"]);
        Assert.Equal("bearer", (string?)esquema["scheme"]);

        foreach ((string caminho, string metodo, JsonNode operacao) in Operacoes(documento))
        {
            bool exigeToken = operacao["security"]?.AsArray()
                .Any(exigencia => exigencia!.AsObject().ContainsKey(DocumentoOpenApi.EsquemaDoToken)) == true;
            if (caminho.StartsWith("/api/pessoas", StringComparison.Ordinal))
            {
                Assert.True(exigeToken, $"{metodo} {caminho} sem o token.");
                Assert.Null(operacao["responses"]!["401"]!["content"]);
                Assert.Null(operacao["responses"]!["403"]!["content"]);
            }
            else
            {
                Assert.False(exigeToken, $"{metodo} {caminho} com o token.");
            }
        }
    }

    // ADR 0006 e D7: a recusa com a lista erros, em application/problem+json; o sucesso com corpo só em application/json.
    [Fact]
    public async Task Descreve_a_recusa_no_formato_unico_e_o_sucesso_em_json()
    {
        JsonNode documento = await LerDocumentoAsync();

        JsonNode erro = documento["components"]!["schemas"]!["ProblemDetails"]!["properties"]!["erros"]!["items"]!;
        Assert.Equal(["campo", "codigo", "mensagem"], erro["properties"]!.AsObject().Select(p => p.Key).Order());
        Assert.Equal(["codigo", "mensagem"], erro["required"]!.AsArray().Select(n => (string)n!).Order());

        foreach ((string caminho, _, JsonNode operacao) in Operacoes(documento))
        {
            foreach ((string codigo, JsonNode? resposta) in operacao["responses"]!.AsObject())
            {
                if (resposta!["content"] is not JsonObject conteudo || caminho.EndsWith("/foto", StringComparison.Ordinal))
                {
                    continue;
                }

                string tipoEsperado = codigo.StartsWith('2') ? DocumentoOpenApi.TipoDoJson : DocumentoOpenApi.TipoDaRecusa;
                Assert.Equal([tipoEsperado], conteudo.Select(t => t.Key));
                if (!codigo.StartsWith('2'))
                {
                    Assert.Equal(
                        "#/components/schemas/ProblemDetails", (string?)conteudo[tipoEsperado]!["schema"]!["$ref"]);
                }
            }
        }
    }

    // D1: os códigos de cada rota, conforme a lista aprovada, numa rota de cada tipo.
    [Theory]
    [InlineData("post", "/api/pessoas", "201 400 401 403 409")]
    [InlineData("get", "/api/pessoas", "200 400 401 403")]
    [InlineData("put", "/api/pessoas/{id}", "200 400 401 403 404 409")]
    [InlineData("delete", "/api/pessoas/{id}", "204 400 401 403 404 409")]
    [InlineData("get", "/api/pessoas/{id}/foto", "200 400 401 403 404")]
    [InlineData("post", "/api/identidade/login", "200 400 401 403 429")]
    [InlineData("post", "/api/identidade/saida", "204 400")]
    public async Task Descreve_os_codigos_de_resposta_da_rota(string metodo, string caminho, string codigos)
    {
        JsonNode documento = await LerDocumentoAsync();

        JsonObject respostas = documento["paths"]![caminho]![metodo]!["responses"]!.AsObject();

        Assert.Equal(codigos.Split(' '), respostas.Select(r => r.Key).Order());
    }

    // D2, D5 e ponto da atividade 6.8: os nomes do contrato e as opções do RF-05 e do RF-07, sem uma opção Todos no papel.
    [Fact]
    public async Task Lista_os_parametros_e_as_opcoes_dos_filtros_da_listagem()
    {
        JsonArray parametros = (await LerDocumentoAsync())["paths"]!["/api/pessoas"]!["get"]!["parameters"]!.AsArray();
        JsonNode situacao = parametros.Single(p => (string?)p!["name"] == "situacao")!;
        JsonNode papel = parametros.Single(p => (string?)p!["name"] == "papel")!;

        Assert.Equal(["pagina", "situacao", "papel", "busca"], parametros.Select(p => (string?)p!["name"]));
        Assert.Equal(["Todas", "Ativas", "Bloqueadas", "Excluidas"], Opcoes(situacao));
        Assert.Equal(["Cliente", "Fornecedor", "Vendedor", "Transportadora", "Colaborador"], Opcoes(papel));
        Assert.Contains("ausente vale todos os papéis", (string?)papel["description"], StringComparison.Ordinal);
    }

    // D6: o corpo do envio e o 200 da leitura como binários, com um tipo por formato da RN-08.
    [Fact]
    public async Task Descreve_a_foto_como_imagem_binaria_nos_formatos_da_RN_08()
    {
        JsonNode foto = (await LerDocumentoAsync())["paths"]!["/api/pessoas/{id}/foto"]!;

        AssertImagemBinaria(foto["put"]!["requestBody"]!["content"]!.AsObject());
        AssertImagemBinaria(foto["get"]!["responses"]!["200"]!["content"]!.AsObject());
        Assert.True((bool?)foto["put"]!["requestBody"]!["required"]);
    }

    // CA-E06-14, ajustado pela D4: fora de desenvolvimento a rota não existe; sem token, o 401 da política de fallback (ADR 0005),
    // como em qualquer rota inexistente.
    [Fact]
    public async Task Em_Production_nao_publica_o_documento()
    {
        await using WebApplicationFactory<Program> producao = api.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using HttpClient cliente = producao.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });

        using HttpResponseMessage semToken = await cliente.GetAsync(Rota, Cancelamento);
        using HttpResponseMessage comToken = await ApiDeTeste.GetComTokenAsync(cliente, Rota, api.MontarToken(), Cancelamento);

        Assert.Equal(HttpStatusCode.Unauthorized, semToken.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, comToken.StatusCode);
        Assert.Empty(await semToken.Content.ReadAsStringAsync(Cancelamento));
        Assert.Empty(await comToken.Content.ReadAsStringAsync(Cancelamento));
    }

    // Sem token, em Development (o ambiente padrão do WebApplicationFactory).
    private async Task<JsonNode> LerDocumentoAsync()
    {
        using HttpClient cliente = api.CreateClient();
        using HttpResponseMessage resposta = await cliente.GetAsync(Rota, Cancelamento);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("application/json", resposta.Content.Headers.ContentType?.MediaType);
        return JsonNode.Parse(await resposta.Content.ReadAsStringAsync(Cancelamento))!;
    }

    // As operações de Pessoas e da Identidade; as rotas só de teste ficam de fora.
    private static IEnumerable<(string Caminho, string Metodo, JsonNode Operacao)> Operacoes(JsonNode documento) =>
        from caminho in documento["paths"]!.AsObject()
        where caminho.Key.StartsWith("/api/pessoas", StringComparison.Ordinal)
            || caminho.Key.StartsWith("/api/identidade/", StringComparison.Ordinal)
        from operacao in caminho.Value!.AsObject()
        select (caminho.Key, operacao.Key, operacao.Value!);

    private static IEnumerable<string?> Opcoes(JsonNode parametro) =>
        parametro["schema"]!["enum"]!.AsArray().Select(opcao => (string?)opcao);

    private static void AssertImagemBinaria(JsonObject conteudo)
    {
        Assert.Equal(["image/jpeg", "image/png", "image/webp"], conteudo.Select(t => t.Key).Order());
        Assert.All(conteudo, tipo => Assert.Equal("binary", (string?)tipo.Value!["schema"]!["format"]));
    }
}
