using ERP.Identidade.Application;
using ERP.Identidade.Application.Login;
using ERP.Identidade.Application.Renovacao;
using ERP.Identidade.Application.Saida;
using ERP.Identidade.Domain;
using ERP.Identidade.Infrastructure.Persistence;
using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Identidade.Infrastructure.Tests;

/// <summary>
/// Renovação e saída pelo DI real, no banco de teste (CA-E05-08 e CA-E05-10; D16 e D17 da atividade 5.6): rotação, reúso,
/// saída e as disputas com uma renovação simultânea ou com conflitos seguidos, com uma releitura do banco no fim. Testes técnicos, sem Trait.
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
        Result<AcessoConcedidoDto> renovacao = await RenovarAsync(r1);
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

    // D6 da atividade 5.9 (RN-ID-12): o reúso que leu a sessão antes de outra renovação gravar lê de novo e encerra a sessão.
    [Fact]
    public async Task No_reuso_simultaneo_a_uma_renovacao_a_sessao_e_encerrada()
    {
        (Usuario usuario, string r1) = await EntrarAsync();
        string r2 = (await RenovarAsync(r1)).Value.TokenDeRenovacao;
        await using AsyncServiceScope atrasada = await EscopoQueJaLeuASessaoAsync(r2);

        string r3 = (await RenovarAsync(r2)).Value.TokenDeRenovacao;
        AssertSessaoEncerrada(await atrasada.ServiceProvider.GetRequiredService<RenovarSessaoHandler>()
            .ExecutarAsync(new RenovarSessaoCommand(r1), Cancelamento));

        Assert.True((await SessaoGravadaAsync(usuario)).Encerrada);
        AssertSessaoEncerrada(await RenovarAsync(r3));
    }

    // D6 da atividade 5.9 (RF-ID-03): depois de dois conflitos seguidos, a terceira gravação encerra a sessão, com sucesso.
    [Fact]
    public async Task Na_saida_com_dois_conflitos_seguidos_a_sessao_e_encerrada()
    {
        (Usuario usuario, string r1) = await EntrarAsync();
        await using ServiceProvider comConflitos = ServicosComConflitos(2);

        Assert.True((await SairAsync(comConflitos, r1)).IsSuccess);

        Assert.True((await SessaoGravadaAsync(usuario)).Encerrada);
    }

    // D6 da atividade 5.9: no terceiro conflito seguido, o erro sobe e a sessão continua; um sucesso com a sessão aberta seria pior.
    [Fact]
    public async Task Na_saida_com_tres_conflitos_seguidos_o_conflito_sobe_e_a_sessao_continua()
    {
        (Usuario usuario, string r1) = await EntrarAsync();
        await using ServiceProvider comConflitos = ServicosComConflitos(3);

        await Assert.ThrowsAsync<ConflitoDeGravacaoException>(() => SairAsync(comConflitos, r1));

        Assert.False((await SessaoGravadaAsync(usuario)).Encerrada);
    }

    public ValueTask DisposeAsync() => _provedor.DisposeAsync();

    private async Task<(Usuario, string)> EntrarAsync()
    {
        (_, Usuario usuario) = await LoginTests.GravarAsync(_provedor);
        await using AsyncServiceScope escopo = _provedor.CreateAsyncScope();
        Result<AcessoConcedidoDto> login = await escopo.ServiceProvider.GetRequiredService<FazerLoginHandler>()
            .ExecutarAsync(new FazerLoginCommand(usuario.Email, LoginTests.Senha), Cancelamento);
        return (usuario, login.Value.TokenDeRenovacao);
    }

    private async Task<Result<AcessoConcedidoDto>> RenovarAsync(string token)
    {
        await using AsyncServiceScope escopo = _provedor.CreateAsyncScope();
        return await escopo.ServiceProvider.GetRequiredService<RenovarSessaoHandler>()
            .ExecutarAsync(new RenovarSessaoCommand(token), Cancelamento);
    }

    private Task<Result> SairAsync(string token) => SairAsync(_provedor, token);

    private static async Task<Result> SairAsync(ServiceProvider provedor, string token)
    {
        await using AsyncServiceScope escopo = provedor.CreateAsyncScope();
        return await escopo.ServiceProvider.GetRequiredService<SairHandler>()
            .ExecutarAsync(new SairCommand(token), Cancelamento);
    }

    // Outro provedor sobre o mesmo banco: só as gravações feitas por ele passam pelo interceptor.
    private ServiceProvider ServicosComConflitos(int conflitos) =>
        LoginTests.Servicos(banco, servicos => servicos.ConfigureDbContext<IdentidadeDbContext>(
            opcoes => opcoes.AddInterceptors(new ConflitosSimulados(conflitos))));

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

    private static void AssertSessaoEncerrada(Result<AcessoConcedidoDto> resultado) =>
        Assert.Equal(SessaoEncerrada, Assert.Single(resultado.Errors).Message);

    /// <summary>As próximas gravações lançam o conflito do EF Core sem gravar, como se outra operação tivesse gravado antes (D6 da atividade 5.9).</summary>
    private sealed class ConflitosSimulados(int conflitos) : SaveChangesInterceptor
    {
        private int _restantes = conflitos;

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (_restantes > 0)
            {
                _restantes--;
                throw new DbUpdateConcurrencyException("Conflito simulado.");
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}
