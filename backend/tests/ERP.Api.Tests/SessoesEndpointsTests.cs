using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ERP.Api.Tests;

/// <summary>
/// Login, renovação e saída pela HTTP, sem token, até o banco de teste (D19 a D21 da atividade 5.6): corpo do acesso,
/// códigos HTTP e ProblemDetails das recusas. Testes técnicos, sem Trait; as regras estão nos testes da Application.
/// </summary>
public class SessoesEndpointsTests(ApiDeTeste api)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly HttpClient _cliente = api.Cliente(ApiDeTeste.NovaOrigem());

    [Fact]
    public async Task O_login_aceito_responde_200_com_os_tokens_o_nome_e_a_razao_social()
    {
        (Empresa empresa, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);

        using HttpResponseMessage resposta = await EntrarAsync(usuario.Email, ApiDeTeste.Senha);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        AcessoConcedidoDto acesso = await LerAcessoAsync(resposta);
        Assert.Equal(empresa.Id.ToString(), new JsonWebToken(acesso.TokenDeAcesso).GetClaim(ClaimsDoToken.Empresa).Value);
        Assert.False(string.IsNullOrEmpty(acesso.TokenDeRenovacao));
        Assert.True(acesso.TokenDeAcessoExpiraEm > DateTimeOffset.UtcNow);
        Assert.Equal(usuario.Nome, acesso.NomeDoUsuario);
        Assert.Equal(empresa.RazaoSocial, acesso.RazaoSocialDaEmpresa);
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
    public async Task Com_a_senha_errada_o_login_responde_401()
    {
        (_, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);

        using HttpResponseMessage resposta = await EntrarAsync(usuario.Email, "cavalo bateria grampa");

        JsonElement problema = await LerProblemaAsync(resposta, HttpStatusCode.Unauthorized);
        Assert.Equal("E-mail ou senha inválidos.", problema.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Com_a_empresa_suspensa_o_login_responde_403()
    {
        (_, Usuario usuario) = await api.CadastrarAsync(empresaSuspensa: true, Cancelamento);

        using HttpResponseMessage resposta = await EntrarAsync(usuario.Email, ApiDeTeste.Senha);

        JsonElement problema = await LerProblemaAsync(resposta, HttpStatusCode.Forbidden);
        Assert.Equal("O acesso da empresa está suspenso.", problema.GetProperty("title").GetString());
    }

    [Fact]
    public async Task A_renovacao_responde_200_com_um_token_novo_e_o_reuso_responde_401()
    {
        string r1 = await EntrarComUsuarioNovoAsync();

        using HttpResponseMessage renovacao = await PostarTokenAsync("renovacao", r1);
        Assert.Equal(HttpStatusCode.OK, renovacao.StatusCode);
        Assert.NotEqual(r1, (await LerAcessoAsync(renovacao)).TokenDeRenovacao);

        using HttpResponseMessage reuso = await PostarTokenAsync("renovacao", r1);
        JsonElement problema = await LerProblemaAsync(reuso, HttpStatusCode.Unauthorized);
        Assert.Equal("Sessão encerrada. Entre novamente.", problema.GetProperty("title").GetString());
    }

    // CA-E05-10 pela HTTP.
    [Fact]
    public async Task A_saida_responde_204_e_depois_a_renovacao_responde_401()
    {
        string r1 = await EntrarComUsuarioNovoAsync();

        using HttpResponseMessage saida = await PostarTokenAsync("saida", r1);
        Assert.Equal(HttpStatusCode.NoContent, saida.StatusCode);

        using HttpResponseMessage renovacao = await PostarTokenAsync("renovacao", r1);
        await LerProblemaAsync(renovacao, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_saida_com_um_valor_nunca_emitido_responde_204()
    {
        using HttpResponseMessage saida = await PostarTokenAsync("saida", "valor-nunca-emitido");

        Assert.Equal(HttpStatusCode.NoContent, saida.StatusCode);
    }

    private Task<HttpResponseMessage> EntrarAsync(string email, string senha) =>
        _cliente.PostAsJsonAsync("/api/identidade/login", new { email, senha }, Cancelamento);

    private Task<HttpResponseMessage> PostarTokenAsync(string acao, string tokenDeRenovacao) =>
        _cliente.PostAsJsonAsync($"/api/identidade/{acao}", new { tokenDeRenovacao }, Cancelamento);

    private async Task<string> EntrarComUsuarioNovoAsync()
    {
        (_, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        using HttpResponseMessage resposta = await EntrarAsync(usuario.Email, ApiDeTeste.Senha);
        return (await LerAcessoAsync(resposta)).TokenDeRenovacao;
    }

    private static async Task<AcessoConcedidoDto> LerAcessoAsync(HttpResponseMessage resposta) =>
        (await resposta.Content.ReadFromJsonAsync<AcessoConcedidoDto>(JsonSerializerOptions.Web, Cancelamento))!;

    private static async Task<JsonElement> LerProblemaAsync(HttpResponseMessage resposta, HttpStatusCode status)
    {
        Assert.Equal(status, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        JsonElement problema = await resposta.Content.ReadFromJsonAsync<JsonElement>(Cancelamento);
        Assert.Equal((int)status, problema.GetProperty("status").GetInt32());
        return problema;
    }
}
