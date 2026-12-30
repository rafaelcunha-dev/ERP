using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using ERP.Identidade.Application;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Api.Tests;

/// <summary>
/// TESTE-01 (ADR 0003, seção 4; D10 a D12 da atividade 5.7): no endpoint sob a política padrão, sem token, com assinatura
/// inválida ou vencido, 401 sem o motivo da recusa; token válido sem uma empresa válida, 403. Testes técnicos, sem Trait, salvo
/// a extensão às rotas de Pessoas (CA-E06-06, CA-437 e CA-438), lidas da tabela de rotas da Api (D21 da atividade 6.1).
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

    // CA-E06-06: as rotas vêm da tabela de rotas, e uma rota nova de api/pessoas entra sem mudar o teste. A recusa sem corpo é da
    // política: a action não leu a requisição (o POST sem corpo seria CorpoInvalido) nem respondeu (ela sempre responde com corpo).
    [Fact]
    [Trait("CA", "CA-437")]
    [Trait("CA", "CA-438")]
    public async Task Cada_rota_de_pessoas_recusa_sem_token_e_sem_empresa_valida_antes_da_operacao()
    {
        List<(HttpMethod Metodo, string Caminho)> rotas = RotasDePessoas();
        Assert.NotEmpty(rotas);

        (string Caso, string? Token, HttpStatusCode Esperado)[] casos =
        [
            ("sem token", null, HttpStatusCode.Unauthorized),
            ("assinatura inválida", api.MontarToken(chave: Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))),
                HttpStatusCode.Unauthorized),
            ("vencido", api.MontarToken(emitidoEm: DateTimeOffset.UtcNow.AddMinutes(-16)), HttpStatusCode.Unauthorized),
            ("sem empresa", api.MontarToken(claims: new Dictionary<string, object>
            {
                [ClaimsDoToken.Usuario] = Guid.CreateVersion7().ToString(),
            }), HttpStatusCode.Forbidden),
            ("empresa inválida", api.MontarToken(claims: new Dictionary<string, object>
            {
                [ClaimsDoToken.Usuario] = Guid.CreateVersion7().ToString(),
                [ClaimsDoToken.Empresa] = "empresa-a",
            }), HttpStatusCode.Forbidden),
        ];

        List<string> falhas = [];
        foreach ((HttpMethod metodo, string caminho) in rotas)
        {
            foreach ((string caso, string? token, HttpStatusCode esperado) in casos)
            {
                using HttpRequestMessage requisicao = new(metodo, caminho);
                if (token is not null)
                {
                    requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                using HttpResponseMessage resposta = await _cliente.SendAsync(requisicao, Cancelamento);
                string corpo = await resposta.Content.ReadAsStringAsync(Cancelamento);
                if (resposta.StatusCode != esperado || corpo.Length > 0)
                {
                    falhas.Add($"{metodo} {caminho}, {caso}: {(int)resposta.StatusCode} {corpo}");
                }
            }
        }

        Assert.Empty(falhas);
    }

    // D12: só o esquema Bearer, sem error nem error_description.
    private static void AssertRecusaSemMotivo(HttpResponseMessage resposta)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        AuthenticationHeaderValue desafio = Assert.Single(resposta.Headers.WwwAuthenticate);
        Assert.Equal("Bearer", desafio.Scheme);
        Assert.Null(desafio.Parameter);
    }

    private Task<HttpResponseMessage> UsarAsync(string token) =>
        ApiDeTeste.GetComTokenAsync(_cliente, $"/{EndpointDeTeste.Rota}", token, Cancelamento);

    // As rotas de api/pessoas, com cada parâmetro trocado por um Guid; a rota só de teste (api/teste/pessoas) fica de fora. Um
    // endpoint sem método declarado aceita qualquer um, e o GET o representa.
    private List<(HttpMethod Metodo, string Caminho)> RotasDePessoas()
    {
        List<(HttpMethod Metodo, string Caminho)> rotas = [];
        foreach (RouteEndpoint endpoint in api.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>())
        {
            string modelo = endpoint.RoutePattern.RawText?.TrimStart('/') ?? "";
            if (modelo != "api/pessoas" && !modelo.StartsWith("api/pessoas/", StringComparison.Ordinal))
            {
                continue;
            }

            string caminho = "/" + string.Join('/', modelo.Split('/')
                .Select(parte => parte.StartsWith('{') ? Guid.CreateVersion7().ToString() : parte));
            foreach (string metodo in endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"])
            {
                rotas.Add((new HttpMethod(metodo), caminho));
            }
        }

        return rotas;
    }
}
