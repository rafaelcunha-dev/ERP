using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.Net.Http.Headers;

namespace ERP.Api.Tests;

/// <summary>
/// Login, renovação e saída pela HTTP, sem token, até o banco de teste (D19 a D21 da atividade 5.6; ADR 0009): o cookie do
/// token de renovação, o cabeçalho próprio contra CSRF, o corpo do acesso, os códigos HTTP e o ProblemDetails das recusas.
/// Testes técnicos dos CA-E07-03 a CA-E07-06, sem Trait; as regras estão nos testes da Application.
/// </summary>
/// <remarks>O cliente não guarda cookies: cada teste envia o cookie que quer apresentar, inclusive um já trocado.</remarks>
public class SessoesEndpointsTests(ApiDeTeste api)
{
    private const string Cookie = "erp-renovacao";
    private const string SessaoEncerrada = "Sessão encerrada. Entre novamente.";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly HttpClient _cliente = ClienteSemCookies(api);

    // CA-E07-03.
    [Fact]
    public async Task O_login_aceito_grava_o_cookie_e_o_corpo_nao_traz_o_token_de_renovacao()
    {
        (Empresa empresa, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        DateTimeOffset antes = DateTimeOffset.UtcNow;

        using HttpResponseMessage resposta = await EntrarAsync(usuario.Email, ApiDeTeste.Senha);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        SetCookieHeaderValue cookie = AssertCookieGravado(resposta);
        // O Set-Cookie leva o prazo em segundos inteiros: o fim da sessão, 12 horas desde o login (RN-ID-11).
        Assert.InRange(cookie.Expires!.Value, antes.AddHours(12).AddSeconds(-1), DateTimeOffset.UtcNow.AddHours(12));
        await AssertCorpoDoAcessoAsync(resposta, empresa, usuario);
    }

    [Fact]
    public async Task Sem_email_e_sem_senha_o_login_responde_400_com_os_dois_erros()
    {
        using HttpResponseMessage resposta = await EntrarAsync("", "");

        JsonElement problema = await LerProblemaAsync(resposta, HttpStatusCode.BadRequest);
        Assert.Equal("O e-mail é obrigatório.", problema.GetProperty("title").GetString());
        Assert.Equal(
            ["Login.Email.Obrigatorio", "Login.Senha.Obrigatoria"],
            problema.GetProperty("erros").EnumerateArray().Select(e => e.GetProperty("codigo").GetString()));
        Assert.All(problema.GetProperty("erros").EnumerateArray(), e => Assert.False(e.TryGetProperty("campo", out _)));
    }

    [Fact]
    public async Task Com_o_JSON_malformado_o_login_responde_400_no_formato_unico()
    {
        using StringContent corpo = new("""{"email": """, Encoding.UTF8, "application/json");
        using HttpResponseMessage resposta = await _cliente.PostAsync("/api/identidade/login", corpo, Cancelamento);

        JsonElement problema = await LerProblemaAsync(resposta, HttpStatusCode.BadRequest);
        Assert.Equal(
            "Requisicao.CorpoInvalido",
            Assert.Single(problema.GetProperty("erros").EnumerateArray()).GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task Com_a_senha_errada_o_login_responde_401_sem_gravar_o_cookie()
    {
        (_, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);

        using HttpResponseMessage resposta = await EntrarAsync(usuario.Email, "cavalo bateria grampa");

        JsonElement problema = await LerProblemaAsync(resposta, HttpStatusCode.Unauthorized);
        Assert.Equal("E-mail ou senha inválidos.", problema.GetProperty("title").GetString());
        Assert.False(resposta.Headers.Contains(HeaderNames.SetCookie));
    }

    [Fact]
    public async Task Com_a_empresa_suspensa_o_login_responde_403_sem_gravar_o_cookie()
    {
        (_, Usuario usuario) = await api.CadastrarAsync(empresaSuspensa: true, Cancelamento);

        using HttpResponseMessage resposta = await EntrarAsync(usuario.Email, ApiDeTeste.Senha);

        JsonElement problema = await LerProblemaAsync(resposta, HttpStatusCode.Forbidden);
        Assert.Equal("O acesso da empresa está suspenso.", problema.GetProperty("title").GetString());
        Assert.False(resposta.Headers.Contains(HeaderNames.SetCookie));
    }

    // CA-E07-04.
    [Fact]
    public async Task A_renovacao_so_com_o_cookie_e_o_cabecalho_troca_o_cookie_e_responde_o_acesso()
    {
        (Empresa empresa, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        using HttpResponseMessage login = await EntrarAsync(usuario.Email, ApiDeTeste.Senha);
        SetCookieHeaderValue doLogin = AssertCookieGravado(login);

        using HttpResponseMessage renovacao = await PostarAsync("renovacao", doLogin.Value.Value);

        Assert.Equal(HttpStatusCode.OK, renovacao.StatusCode);
        SetCookieHeaderValue novo = AssertCookieGravado(renovacao);
        Assert.NotEqual(doLogin.Value, novo.Value);
        Assert.Equal(doLogin.Expires, novo.Expires); // A renovação não estende a sessão (RN-ID-11).
        await AssertCorpoDoAcessoAsync(renovacao, empresa, usuario);
    }

    // CA-E07-04, parte "E": o reúso encerra a sessão (RN-ID-12), e o cookie novo também deixa de valer.
    [Fact]
    public async Task O_cookie_anterior_apresentado_de_novo_e_recusado_e_encerra_a_sessao()
    {
        string r1 = await EntrarComUsuarioNovoAsync();
        using HttpResponseMessage renovacao = await PostarAsync("renovacao", r1);
        string r2 = AssertCookieGravado(renovacao).Value.Value!;

        using HttpResponseMessage reuso = await PostarAsync("renovacao", r1);
        await AssertSessaoEncerradaAsync(reuso);

        using HttpResponseMessage depois = await PostarAsync("renovacao", r2);
        await AssertSessaoEncerradaAsync(depois);
    }

    // CA-E07-04, parte "E" (RN-ID-13).
    [Fact]
    public async Task A_renovacao_sem_o_cookie_responde_401_com_a_sessao_encerrada()
    {
        using HttpResponseMessage resposta = await PostarAsync("renovacao", cookie: null);

        await AssertSessaoEncerradaAsync(resposta);
    }

    // CA-E07-05 (RF-ID-03).
    [Fact]
    public async Task A_saida_responde_204_apaga_o_cookie_e_depois_a_renovacao_e_recusada()
    {
        string r1 = await EntrarComUsuarioNovoAsync();

        using HttpResponseMessage saida = await PostarAsync("saida", r1);

        Assert.Equal(HttpStatusCode.NoContent, saida.StatusCode);
        SetCookieHeaderValue apagado = CookieDaResposta(saida);
        Assert.Equal("/api/identidade", apagado.Path.Value); // Com outro Path, o navegador não apagaria o cookie.
        Assert.True(apagado.Expires < DateTimeOffset.UtcNow);

        using HttpResponseMessage renovacao = await PostarAsync("renovacao", r1);
        await AssertSessaoEncerradaAsync(renovacao);
    }

    // CA-E07-05, parte "E".
    [Theory]
    [InlineData(null)]
    [InlineData("valor-nunca-emitido")]
    public async Task A_saida_sem_o_cookie_ou_com_um_valor_nunca_emitido_responde_204(string? cookie)
    {
        using HttpResponseMessage saida = await PostarAsync("saida", cookie);

        Assert.Equal(HttpStatusCode.NoContent, saida.StatusCode);
    }

    // CA-E07-06: o cabeçalho é conferido antes de o cookie ser lido.
    [Theory]
    [InlineData("renovacao")]
    [InlineData("saida")]
    public async Task Sem_o_cabecalho_proprio_responde_400_e_a_sessao_nao_muda(string acao)
    {
        string r1 = await EntrarComUsuarioNovoAsync();

        using HttpResponseMessage resposta = await PostarAsync(acao, r1, comCabecalho: false);

        JsonElement problema = await LerProblemaAsync(resposta, HttpStatusCode.BadRequest);
        Assert.Equal("A requisição precisa do cabeçalho X-ERP-Sessao.", problema.GetProperty("title").GetString());
        Assert.Equal(
            "Requisicao.CabecalhoDeSessaoAusente",
            Assert.Single(problema.GetProperty("erros").EnumerateArray()).GetProperty("codigo").GetString());
        Assert.False(resposta.Headers.Contains(HeaderNames.SetCookie));

        // O mesmo token continua valendo: trocado, ele seria um reúso; com a sessão encerrada, seria recusado.
        using HttpResponseMessage renovacao = await PostarAsync("renovacao", r1);
        Assert.Equal(HttpStatusCode.OK, renovacao.StatusCode);
    }

    private static HttpClient ClienteSemCookies(ApiDeTeste api)
    {
        HttpClient cliente = api.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
        });
        cliente.DefaultRequestHeaders.Add(ApiDeTeste.CabecalhoDaOrigem, ApiDeTeste.NovaOrigem());
        return cliente;
    }

    private Task<HttpResponseMessage> EntrarAsync(string email, string senha) =>
        _cliente.PostAsJsonAsync("/api/identidade/login", new { email, senha }, Cancelamento);

    // Sem corpo: o token vai só no cookie, e o cabeçalho próprio, com o valor que o frontend envia (ADR 0009, seção 3).
    private async Task<HttpResponseMessage> PostarAsync(string acao, string? cookie, bool comCabecalho = true)
    {
        using HttpRequestMessage requisicao = new(HttpMethod.Post, $"/api/identidade/{acao}");
        if (cookie is not null)
        {
            requisicao.Headers.Add(HeaderNames.Cookie, $"{Cookie}={cookie}");
        }

        if (comCabecalho)
        {
            requisicao.Headers.Add("X-ERP-Sessao", "1");
        }

        return await _cliente.SendAsync(requisicao, Cancelamento);
    }

    private async Task<string> EntrarComUsuarioNovoAsync()
    {
        (_, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        using HttpResponseMessage resposta = await EntrarAsync(usuario.Email, ApiDeTeste.Senha);
        return AssertCookieGravado(resposta).Value.Value!;
    }

    private static SetCookieHeaderValue CookieDaResposta(HttpResponseMessage resposta) =>
        Assert.Single(SetCookieHeaderValue.ParseList([.. resposta.Headers.GetValues(HeaderNames.SetCookie)]), c => c.Name == Cookie);

    // Os atributos do ADR 0009, seção 2; o valor é o token de renovação.
    private static SetCookieHeaderValue AssertCookieGravado(HttpResponseMessage resposta)
    {
        SetCookieHeaderValue cookie = CookieDaResposta(resposta);
        Assert.True(cookie.HttpOnly);
        Assert.True(cookie.Secure);
        Assert.Equal(SameSiteMode.Strict, cookie.SameSite);
        Assert.Equal("/api/identidade", cookie.Path.Value);
        Assert.False(string.IsNullOrEmpty(cookie.Value.Value));
        Assert.NotNull(cookie.Expires);
        return cookie;
    }

    // O corpo do CA-E07-03: exatamente estes quatro campos, sem o token de renovação e sem o fim da sessão.
    private static async Task AssertCorpoDoAcessoAsync(HttpResponseMessage resposta, Empresa empresa, Usuario usuario)
    {
        JsonElement corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>(Cancelamento);
        Assert.Equal(
            ["nomeDoUsuario", "razaoSocialDaEmpresa", "tokenDeAcesso", "tokenDeAcessoExpiraEm"],
            corpo.EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(
            empresa.Id.ToString(),
            new JsonWebToken(corpo.GetProperty("tokenDeAcesso").GetString()).GetClaim(ClaimsDoToken.Empresa).Value);
        Assert.True(corpo.GetProperty("tokenDeAcessoExpiraEm").GetDateTimeOffset() > DateTimeOffset.UtcNow);
        Assert.Equal(usuario.Nome, corpo.GetProperty("nomeDoUsuario").GetString());
        Assert.Equal(empresa.RazaoSocial, corpo.GetProperty("razaoSocialDaEmpresa").GetString());
    }

    // RN-ID-13; a recusa não grava nem apaga o cookie.
    private static async Task AssertSessaoEncerradaAsync(HttpResponseMessage resposta)
    {
        JsonElement problema = await LerProblemaAsync(resposta, HttpStatusCode.Unauthorized);
        Assert.Equal(SessaoEncerrada, problema.GetProperty("title").GetString());
        Assert.False(resposta.Headers.Contains(HeaderNames.SetCookie));
    }

    private static async Task<JsonElement> LerProblemaAsync(HttpResponseMessage resposta, HttpStatusCode status)
    {
        Assert.Equal(status, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        JsonElement problema = await resposta.Content.ReadFromJsonAsync<JsonElement>(Cancelamento);
        Assert.Equal((int)status, problema.GetProperty("status").GetInt32());
        return problema;
    }
}
