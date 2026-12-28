using ERP.Identidade.Application;
using ERP.Identidade.Application.Login;
using ERP.Identidade.Application.Renovacao;
using ERP.Identidade.Application.Saida;
using ERP.Identidade.Domain;
using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Identidade.Infrastructure.Tests;

/// <summary>
/// Renovação e saída pelo DI real, no banco de teste (CA-E05-08 e CA-E05-10; D16 e D17 da atividade 5.6): rotação, reúso,
/// saída e as disputas com uma renovação simultânea, com uma releitura do banco no fim. Testes técnicos, sem Trait.
/// </summary>
public class RenovacaoESaidaTests(BancoDeTeste banco) : IAsyncDisposable
{
    private const string SessaoEncerrada = "Sessão encerrada. Entre novamente.";

    private readonly ServiceProvider _provedor = LoginTests.Servicos(banco);

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_renovacao_troca_o_token_e_o_reuso_do_anterior_encerra_a_sessao_no_banco()
    {
        (Usuario usuario, string r1) = await EntrarAsync();
        Result<AcessoConcedido> renovacao = await RenovarAsync(r1);
        Assert.True(renovacao.IsSuccess);
        string r2 = renovacao.Value.TokenDeRenovacao;
        Assert.NotEqual(r1, r2);

        AssertSessaoEncerrada(await RenovarAsync(r1));

        Assert.True((await SessaoGravadaAsync(usuario)).Encerrada);
        AssertSessaoEncerrada(await RenovarAsync(r2));
    }

    [Fact]
    public async Task Depois_da_saida_a_renovacao_e_recusada()
    {
        (Usuario usuario, string r1) = await EntrarAsync();

        Assert.True((await SairAsync(r1)).IsSuccess);

        Assert.True((await SessaoGravadaAsync(usuario)).Encerrada);
        AssertSessaoEncerrada(await RenovarAsync(r1));
    }

    // D16: a requisição que leu a sessão antes da outra gravar perde a disputa, e a sessão segue com o token da que ganhou.
    [Fact]
    public async Task Na_renovacao_simultanea_a_que_perde_e_recusada_e_a_sessao_continua()
    {
        (Usuario usuario, string r1) = await EntrarAsync();
        await using AsyncServiceScope atrasada = await EscopoQueJaLeuASessaoAsync(r1);

        string r2 = (await RenovarAsync(r1)).Value.TokenDeRenovacao;
        AssertSessaoEncerrada(await atrasada.ServiceProvider.GetRequiredService<RenovarSessaoHandler>()
            .ExecutarAsync(new RenovarSessaoCommand(r1), Cancelamento));

        Sessao gravada = await SessaoGravadaAsync(usuario);
        Assert.False(gravada.Encerrada);
        Assert.Equal(Hash(r2), gravada.HashDoTokenVigente);
        Assert.True((await RenovarAsync(r2)).IsSuccess);
    }

    // D17: a saída que leu a sessão antes de uma renovação gravar tenta de novo e encerra a sessão.
    [Fact]
    public async Task Na_saida_simultanea_a_uma_renovacao_a_sessao_e_encerrada()
    {
        (Usuario usuario, string r1) = await EntrarAsync();
        await using AsyncServiceScope atrasada = await EscopoQueJaLeuASessaoAsync(r1);

        string r2 = (await RenovarAsync(r1)).Value.TokenDeRenovacao;
        Assert.True((await atrasada.ServiceProvider.GetRequiredService<SairHandler>()
            .ExecutarAsync(new SairCommand(r1), Cancelamento)).IsSuccess);

        Assert.True((await SessaoGravadaAsync(usuario)).Encerrada);
        AssertSessaoEncerrada(await RenovarAsync(r2));
    }

    public ValueTask DisposeAsync() => _provedor.DisposeAsync();

    private async Task<(Usuario, string)> EntrarAsync()
    {
        (_, Usuario usuario) = await LoginTests.GravarAsync(_provedor);
        await using AsyncServiceScope escopo = _provedor.CreateAsyncScope();
        Result<AcessoConcedido> login = await escopo.ServiceProvider.GetRequiredService<FazerLoginHandler>()
            .ExecutarAsync(new FazerLoginCommand(usuario.Email, LoginTests.Senha), Cancelamento);
        return (usuario, login.Value.TokenDeRenovacao);
    }

    private async Task<Result<AcessoConcedido>> RenovarAsync(string token)
    {
        await using AsyncServiceScope escopo = _provedor.CreateAsyncScope();
        return await escopo.ServiceProvider.GetRequiredService<RenovarSessaoHandler>()
            .ExecutarAsync(new RenovarSessaoCommand(token), Cancelamento);
    }

    private async Task<Result> SairAsync(string token)
    {
        await using AsyncServiceScope escopo = _provedor.CreateAsyncScope();
        return await escopo.ServiceProvider.GetRequiredService<SairHandler>()
            .ExecutarAsync(new SairCommand(token), Cancelamento);
    }

    // O contexto do escopo fica com a sessão lida (rastreada) antes da outra requisição gravar.
    private async Task<AsyncServiceScope> EscopoQueJaLeuASessaoAsync(string token)
    {
        AsyncServiceScope escopo = _provedor.CreateAsyncScope();
        Assert.NotNull(await escopo.ServiceProvider.GetRequiredService<ISessaoRepository>()
            .ObterEmVigorPeloHashAsync(Hash(token), DateTimeOffset.UtcNow, Cancelamento));
        return escopo;
    }

    private string Hash(string token) => _provedor.GetRequiredService<IGeradorDeTokenDeRenovacao>().CalcularHash(token);

    private async Task<Sessao> SessaoGravadaAsync(Usuario usuario)
    {
        await using var contexto = banco.CriarContexto();
        return await contexto.Sessoes.SingleAsync(s => s.UsuarioId == usuario.Id, Cancelamento);
    }

    private static void AssertSessaoEncerrada(Result<AcessoConcedido> resultado) =>
        Assert.Equal(SessaoEncerrada, Assert.Single(resultado.Errors).Message);
}
