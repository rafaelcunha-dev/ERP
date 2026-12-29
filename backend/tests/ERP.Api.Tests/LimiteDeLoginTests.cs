using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ERP.Identidade.Domain;

namespace ERP.Api.Tests;

/// <summary>
/// Limite de tentativas de login (RNF-ID-01): 10 por janela para cada origem, com 429 a partir da 11.ª, sem bloqueio da conta.
/// A janela de teste tem 2 segundos (CA-ID-60); as tentativas de enchimento vão sem senha, para não gastar o hash.
/// </summary>
public class LimiteDeLoginTests(ApiDeTeste api)
{
    private const string MensagemDoLimite = "Muitas tentativas. Aguarde um minuto e tente novamente.";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("CA", "CA-ID-59")]
    public async Task A_11a_tentativa_da_mesma_origem_responde_429_mesmo_com_os_dados_corretos()
    {
        (_, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        HttpClient origem = api.Cliente(ApiDeTeste.NovaOrigem());
        await EncherAsync(origem);

        using HttpResponseMessage resposta = await EntrarAsync(origem, usuario.Email, ApiDeTeste.Senha);

        Assert.Equal(HttpStatusCode.TooManyRequests, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        JsonElement problema = await resposta.Content.ReadFromJsonAsync<JsonElement>(Cancelamento);
        Assert.Equal(MensagemDoLimite, problema.GetProperty("title").GetString());
        Assert.False(problema.TryGetProperty("tokenDeAcesso", out _));
    }

    [Fact]
    [Trait("CA", "CA-ID-60")]
    public async Task Passada_a_janela_a_tentativa_correta_da_mesma_origem_e_aceita()
    {
        (_, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        HttpClient origem = api.Cliente(ApiDeTeste.NovaOrigem());
        await EncherAsync(origem);

        await Task.Delay(ApiDeTeste.JanelaDoLimite + TimeSpan.FromSeconds(1), Cancelamento);
        using HttpResponseMessage resposta = await EntrarAsync(origem, usuario.Email, ApiDeTeste.Senha);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    [Trait("CA", "CA-ID-61")]
    public async Task Com_uma_origem_no_limite_outra_origem_entra()
    {
        (_, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        await EncherAsync(api.Cliente(ApiDeTeste.NovaOrigem()));

        using HttpResponseMessage resposta = await EntrarAsync(api.Cliente(ApiDeTeste.NovaOrigem()), usuario.Email, ApiDeTeste.Senha);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    [Trait("CA", "CA-ID-62")]
    public async Task Vinte_senhas_erradas_de_origens_diferentes_nao_bloqueiam_a_conta()
    {
        (_, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        for (int i = 0; i < 20; i++)
        {
            using HttpResponseMessage errada = await EntrarAsync(api.Cliente(ApiDeTeste.NovaOrigem()), usuario.Email, "cavalo bateria grampa");
            Assert.Equal(HttpStatusCode.Unauthorized, errada.StatusCode);
        }

        using HttpResponseMessage resposta = await EntrarAsync(api.Cliente(ApiDeTeste.NovaOrigem()), usuario.Email, ApiDeTeste.Senha);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    // O limite é só do login: a renovação fica de fora.
    [Fact]
    public async Task A_renovacao_nao_tem_limite_de_tentativas()
    {
        (_, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        HttpClient origem = api.Cliente(ApiDeTeste.NovaOrigem());
        using HttpResponseMessage login = await EntrarAsync(origem, usuario.Email, ApiDeTeste.Senha);
        string token = await TokenDeRenovacaoAsync(login);

        for (int i = 0; i <= 10; i++)
        {
            using HttpResponseMessage renovacao = await origem.PostAsJsonAsync("/api/identidade/renovacao", new { tokenDeRenovacao = token }, Cancelamento);
            Assert.Equal(HttpStatusCode.OK, renovacao.StatusCode);
            token = await TokenDeRenovacaoAsync(renovacao);
        }
    }

    // Dez tentativas recusadas pelos obrigatórios: contam no limite e não passam pelo hash.
    private static async Task EncherAsync(HttpClient origem)
    {
        for (int i = 0; i < 10; i++)
        {
            using HttpResponseMessage resposta = await EntrarAsync(origem, "ninguem@teste.com", "");
            Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        }
    }

    private static Task<HttpResponseMessage> EntrarAsync(HttpClient origem, string email, string senha) =>
        origem.PostAsJsonAsync("/api/identidade/login", new { email, senha }, Cancelamento);

    private static async Task<string> TokenDeRenovacaoAsync(HttpResponseMessage resposta) =>
        (await resposta.Content.ReadFromJsonAsync<JsonElement>(Cancelamento)).GetProperty("tokenDeRenovacao").GetString()!;
}
