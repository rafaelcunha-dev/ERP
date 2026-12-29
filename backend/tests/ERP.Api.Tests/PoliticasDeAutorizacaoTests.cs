using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using ERP.Identidade.Application;

namespace ERP.Api.Tests;

/// <summary>
/// TESTE-01 (ADR 0003, seção 4; D10 a D12 da atividade 5.7): no endpoint sob a política padrão, sem token, com assinatura
/// inválida ou vencido, 401 sem o motivo da recusa; token válido sem uma empresa válida, 403. Teste técnico, sem Trait; a
/// extensão aos endpoints de Pessoas é da Etapa 06.
/// </summary>
public class PoliticasDeAutorizacaoTests(ApiDeTeste api)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly HttpClient _cliente = api.Cliente(ApiDeTeste.NovaOrigem());

    [Fact]
    public async Task Sem_token_responde_401_sem_o_motivo()
    {
        using HttpResponseMessage resposta = await _cliente.GetAsync($"/{EndpointDeTeste.Rota}", Cancelamento);

        AssertRecusaSemMotivo(resposta);
    }

    [Fact]
    public async Task Com_assinatura_invalida_responde_401_sem_o_motivo()
    {
        using HttpResponseMessage resposta =
            await UsarAsync(api.MontarToken(chave: Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))));

        AssertRecusaSemMotivo(resposta);
    }

    [Fact]
    public async Task Com_o_token_vencido_responde_401_sem_o_motivo()
    {
        using HttpResponseMessage resposta = await UsarAsync(api.MontarToken(emitidoEm: DateTimeOffset.UtcNow.AddMinutes(-16)));

        AssertRecusaSemMotivo(resposta);
    }

    [Theory]
    [InlineData("sem empresa")]
    [InlineData("formato inválido")]
    [InlineData("Guid.Empty")]
    [InlineData("duas empresas")]
    public async Task Token_valido_sem_uma_empresa_valida_responde_403(string caso)
    {
        Dictionary<string, object> claims = new() { [ClaimsDoToken.Usuario] = Guid.CreateVersion7().ToString() };
        switch (caso)
        {
            case "sem empresa":
                break;
            case "formato inválido":
                claims[ClaimsDoToken.Empresa] = "empresa-a";
                break;
            case "Guid.Empty":
                claims[ClaimsDoToken.Empresa] = Guid.Empty.ToString();
                break;
            case "duas empresas":
                claims[ClaimsDoToken.Empresa] = new[] { Guid.CreateVersion7().ToString(), Guid.CreateVersion7().ToString() };
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(caso), caso, null);
        }

        using HttpResponseMessage resposta = await UsarAsync(api.MontarToken(claims: claims));

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    // Controle dos testes 403: o mesmo token, com exatamente uma empresa válida, é aceito.
    [Fact]
    public async Task Token_valido_com_uma_empresa_responde_200()
    {
        Dictionary<string, object> claims = new()
        {
            [ClaimsDoToken.Usuario] = Guid.CreateVersion7().ToString(),
            [ClaimsDoToken.Empresa] = Guid.CreateVersion7().ToString(),
        };

        using HttpResponseMessage resposta = await UsarAsync(api.MontarToken(claims: claims));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    // D12: só o esquema Bearer, sem error nem error_description.
    private static void AssertRecusaSemMotivo(HttpResponseMessage resposta)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        AuthenticationHeaderValue desafio = Assert.Single(resposta.Headers.WwwAuthenticate);
        Assert.Equal("Bearer", desafio.Scheme);
        Assert.Null(desafio.Parameter);
    }

    private async Task<HttpResponseMessage> UsarAsync(string token)
    {
        using HttpRequestMessage requisicao = new(HttpMethod.Get, $"/{EndpointDeTeste.Rota}");
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _cliente.SendAsync(requisicao, Cancelamento);
    }
}
