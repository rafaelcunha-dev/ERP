using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using ERP.Api.Identidade;
using ERP.Identidade.Application.Usuarios;
using ERP.Identidade.Domain;
using ERP.SharedKernel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace ERP.Api.Tests;

/// <summary>
/// Validação do token pela Api, no endpoint só de teste (D4, D7 e D8 da atividade 5.7; ADR 0005, seção 4): recusa estrita
/// (CA-E05-11), prazo exato sem tolerância (CA-ID-63 e CA-ID-64) e sem bloqueio imediato (CA-ID-67, CA-ID-80, CA-ID-105 e a parte
/// "E" do CA-E05-09). Os critérios técnicos (CA-E05) não têm Trait.
/// </summary>
public class ValidacaoDoTokenTests(ApiDeTeste api)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly HttpClient _cliente = api.Cliente(ApiDeTeste.NovaOrigem());

    [Fact]
    public async Task Sem_token_responde_401()
    {
        using HttpResponseMessage resposta = await _cliente.GetAsync($"/{EndpointDeTeste.Rota}", Cancelamento);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Com_o_token_do_login_responde_200_com_o_usuario()
    {
        (_, Usuario usuario, AcessoConcedidoResponse acesso) = await EntrarComUsuarioNovoAsync();

        using HttpResponseMessage resposta = await UsarAsync(acesso.TokenDeAcesso);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(usuario.Id.ToString(), await resposta.Content.ReadAsStringAsync(Cancelamento));
    }

    // Controle dos testes de recusa: o token montado no teste, dentro das regras, é aceito.
    [Fact]
    public async Task O_token_montado_dentro_das_regras_responde_200()
    {
        using HttpResponseMessage resposta = await UsarAsync(api.MontarToken());

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    // CA-E05-11.
    [Theory]
    [InlineData("sem assinatura")]
    [InlineData("HS512")]
    [InlineData("outro emissor")]
    [InlineData("outro público")]
    [InlineData("outra chave")]
    public async Task O_token_fora_das_regras_responde_401(string caso)
    {
        string token = caso switch
        {
            "sem assinatura" => api.MontarToken(algoritmo: null),
            "HS512" => api.MontarToken(algoritmo: SecurityAlgorithms.HmacSha512),
            "outro emissor" => api.MontarToken(emissor: "outro-emissor"),
            "outro público" => api.MontarToken(publico: "outro-publico"),
            "outra chave" => api.MontarToken(chave: Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))),
            _ => throw new ArgumentOutOfRangeException(nameof(caso), caso, null),
        };

        using HttpResponseMessage resposta = await UsarAsync(token);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    [Trait("CA", "CA-ID-63")]
    public async Task O_token_emitido_ha_14_minutos_e_aceito()
    {
        using HttpResponseMessage resposta = await UsarAsync(api.MontarToken(emitidoEm: DateTimeOffset.UtcNow.AddMinutes(-14)));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    // Com a tolerância padrão de 5 minutos, este token seria aceito: o teste também prova a tolerância zerada (D7).
    [Fact]
    [Trait("CA", "CA-ID-64")]
    public async Task O_token_emitido_ha_15_minutos_e_recusado_com_401()
    {
        using HttpResponseMessage resposta = await UsarAsync(api.MontarToken(emitidoEm: DateTimeOffset.UtcNow.AddMinutes(-15)));

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    // Também a parte "E" do CA-E05-09, para o usuário bloqueado.
    [Fact]
    [Trait("CA", "CA-ID-67")]
    public async Task Depois_do_bloqueio_do_usuario_o_token_ja_emitido_continua_aceito()
    {
        (_, Usuario usuario, AcessoConcedidoResponse acesso) = await EntrarComUsuarioNovoAsync();
        await api.AlterarAsync<Usuario>(usuario.Id, u => Assert.True(u.Bloquear().IsSuccess), Cancelamento);

        using HttpResponseMessage resposta = await UsarAsync(acesso.TokenDeAcesso);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    // Parte "E" do CA-E05-09, para a empresa bloqueada (suspensa).
    [Fact]
    public async Task Depois_da_suspensao_da_empresa_o_token_ja_emitido_continua_aceito()
    {
        (Empresa empresa, _, AcessoConcedidoResponse acesso) = await EntrarComUsuarioNovoAsync();
        await api.AlterarAsync<Empresa>(empresa.Id, e => Assert.True(e.Suspender().IsSuccess), Cancelamento);

        using HttpResponseMessage resposta = await UsarAsync(acesso.TokenDeAcesso);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    [Trait("CA", "CA-ID-80")]
    public async Task Depois_da_saida_o_token_de_acesso_da_sessao_continua_aceito()
    {
        (_, _, AcessoConcedidoResponse acesso) = await EntrarComUsuarioNovoAsync();

        // Sem corpo: o cliente envia o cookie gravado no login, e o cabeçalho próprio vai no pedido (ADR 0009).
        using HttpRequestMessage pedido = new(HttpMethod.Post, "/api/identidade/saida") { Headers = { { "X-ERP-Sessao", "1" } } };
        using HttpResponseMessage saida = await _cliente.SendAsync(pedido, Cancelamento);
        Assert.Equal(HttpStatusCode.NoContent, saida.StatusCode);

        using HttpResponseMessage resposta = await UsarAsync(acesso.TokenDeAcesso);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    // D7 da atividade 5.8: a redefinição pelo handler do DI real da Api, que também comprova o registro dele.
    [Fact]
    [Trait("CA", "CA-ID-105")]
    public async Task Depois_da_redefinicao_de_senha_o_token_ja_emitido_continua_aceito()
    {
        (_, Usuario usuario, AcessoConcedidoResponse acesso) = await EntrarComUsuarioNovoAsync();
        await using (AsyncServiceScope escopo = api.Services.CreateAsyncScope())
        {
            Result redefinicao = await escopo.ServiceProvider.GetRequiredService<RedefinirSenhaHandler>()
                .ExecutarAsync(new RedefinirSenhaCommand(usuario.Email, "ponte azul janela verde"), Cancelamento);
            Assert.True(redefinicao.IsSuccess);
        }

        using HttpResponseMessage resposta = await UsarAsync(acesso.TokenDeAcesso);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    private Task<HttpResponseMessage> UsarAsync(string token) =>
        ApiDeTeste.GetComTokenAsync(_cliente, $"/{EndpointDeTeste.Rota}", token, Cancelamento);

    private async Task<(Empresa Empresa, Usuario Usuario, AcessoConcedidoResponse Acesso)> EntrarComUsuarioNovoAsync()
    {
        (Empresa empresa, Usuario usuario) = await api.CadastrarAsync(cancellationToken: Cancelamento);
        using HttpResponseMessage resposta = await _cliente.PostAsJsonAsync(
            "/api/identidade/login", new { email = usuario.Email, senha = ApiDeTeste.Senha }, Cancelamento);
        resposta.EnsureSuccessStatusCode();
        AcessoConcedidoResponse acesso =
            (await resposta.Content.ReadFromJsonAsync<AcessoConcedidoResponse>(JsonSerializerOptions.Web, Cancelamento))!;
        return (empresa, usuario, acesso);
    }
}
