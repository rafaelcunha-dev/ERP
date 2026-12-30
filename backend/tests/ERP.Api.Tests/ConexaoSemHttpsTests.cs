using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ERP.Api.Tests;

/// <summary>
/// ADR 0008 e RNF-02, comunicação: a requisição por HTTP é recusada com 400 no formato único, antes da autenticação, sem
/// executar a operação nem devolver dados (CA-442). Teste técnico do /health, sem Trait.
/// </summary>
public class ConexaoSemHttpsTests(ApiDeTeste api)
{
    private const string MariaSilva = """{"tipo": "Fisica", "nome": "Maria Silva", "email": "maria@exemplo.com.br"}""";

    private const string Recusa =
        """[{"codigo": "Requisicao.ConexaoSemHttps", "mensagem": "A requisição precisa usar uma conexão criptografada (HTTPS)."}]""";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    // Cada rota com o id de uma pessoa da empresa do token, com e sem o token: sem a recusa, a consulta devolveria a pessoa, o
    // POST gravaria outra, e sem o token a resposta seria o 401 da política, que vem depois da recusa.
    [Fact]
    [Trait("CA", "CA-442")]
    public async Task Cada_rota_de_pessoas_pedida_por_HTTP_e_recusada_sem_nenhum_dado_e_sem_gravar()
    {
        HttpClient comHttps = api.Cliente(ApiDeTeste.NovaOrigem());
        string token = api.MontarToken();
        Guid id = await CadastrarAsync(comHttps, token);

        IReadOnlyList<(HttpMethod Metodo, string Caminho)> rotas = api.RotasDePessoas(id);
        Assert.NotEmpty(rotas);

        using HttpClient semHttps = api.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("http://localhost") });
        List<string> falhas = [];
        foreach ((HttpMethod metodo, string caminho) in rotas)
        {
            foreach (string? tokenDoCaso in (string?[])[token, null])
            {
                using HttpRequestMessage requisicao = Requisicao(metodo, caminho, tokenDoCaso);
                using HttpResponseMessage resposta = await semHttps.SendAsync(requisicao, Cancelamento);
                string? falha = await FalhaAsync(resposta);
                if (falha is not null)
                {
                    falhas.Add($"{metodo} {caminho}, {(tokenDoCaso is null ? "sem token" : "com token")}: {falha}");
                }
            }
        }

        Assert.Empty(falhas);
        Assert.Equal(1, await QuantidadeAsync(comHttps, token));
    }

    [Fact]
    public async Task O_health_pedido_por_HTTP_e_recusado()
    {
        using HttpClient semHttps = api.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("http://localhost") });

        using HttpResponseMessage resposta = await semHttps.GetAsync("/health", Cancelamento);

        Assert.Null(await FalhaAsync(resposta));
    }

    // A recusa esperada: 400, problem+json, só o erro da conexão e nenhum dado da pessoa; null quando a resposta é essa.
    private static async Task<string?> FalhaAsync(HttpResponseMessage resposta)
    {
        string corpo = await resposta.Content.ReadAsStringAsync(Cancelamento);
        bool recusada = resposta.StatusCode == HttpStatusCode.BadRequest
            && resposta.Content.Headers.ContentType?.MediaType == "application/problem+json"
            && JsonNode.DeepEquals(JsonNode.Parse(Recusa), JsonNode.Parse(corpo)?["erros"])
            && !corpo.Contains("Maria Silva", StringComparison.Ordinal);
        return recusada ? null : $"{(int)resposta.StatusCode} {corpo}";
    }

    private static HttpRequestMessage Requisicao(HttpMethod metodo, string caminho, string? token)
    {
        HttpRequestMessage requisicao = new(metodo, caminho);
        if (token is not null)
        {
            requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (metodo == HttpMethod.Post || metodo == HttpMethod.Put)
        {
            requisicao.Content = new StringContent(MariaSilva, Encoding.UTF8, "application/json");
        }

        return requisicao;
    }

    private static async Task<Guid> CadastrarAsync(HttpClient cliente, string token)
    {
        using HttpRequestMessage requisicao = Requisicao(HttpMethod.Post, "/api/pessoas", token);
        using HttpResponseMessage resposta = await cliente.SendAsync(requisicao, Cancelamento);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return JsonNode.Parse(await resposta.Content.ReadAsStringAsync(Cancelamento))!["id"]!.GetValue<Guid>();
    }

    private static async Task<int> QuantidadeAsync(HttpClient cliente, string token)
    {
        using HttpRequestMessage requisicao = Requisicao(HttpMethod.Get, $"/{PreparacaoDePessoas.Rota}/quantidade", token);
        using HttpResponseMessage resposta = await cliente.SendAsync(requisicao, Cancelamento);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return JsonNode.Parse(await resposta.Content.ReadAsStringAsync(Cancelamento))!.GetValue<int>();
    }
}
