using ERP.Identidade.Application.Login;
using ERP.Identidade.Application.Renovacao;
using ERP.Identidade.Application.Tests.Dubles;
using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Tests;

/// <summary>Renovação (RF-ID-02, RN-ID-11 a RN-ID-13; D16) com dublês, sem banco: rotação, reúso, prazo da sessão, situações e conflito.</summary>
public class RenovarSessaoHandlerTests
{
    private const string Email = "ana@empresa.com";
    private const string Senha = "cavalo bateria grampo";
    private const string SessaoEncerrada = "Sessão encerrada. Entre novamente.";

    private static readonly DateTimeOffset _login = new(2026, 12, 28, 8, 0, 0, TimeSpan.FromHours(-3));

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly BancoEmMemoria _banco = new();
    private readonly HashDeSenhaDeTeste _hash = new();
    private readonly EmissorDeTeste _emissor = new();
    private readonly GeradorDeTeste _gerador = new();
    private readonly RelogioDeTeste _relogio = new(_login);
    private readonly Empresa _empresa = Empresa.Cadastrar("12.345.678/0001-95", "Empresa A Ltda").Value;
    private readonly Usuario _usuario;

    public RenovarSessaoHandlerTests()
    {
        _usuario = Usuario.Cadastrar(_empresa, "Ana Souza", Email, HashDeSenhaDeTeste.HashDe(Senha)).Value;
        _banco.Empresas.Add(_empresa);
        _banco.Usuarios.Add(_usuario);
    }

    [Fact]
    [Trait("CA", "CA-ID-68")]
    public async Task A_renovacao_com_o_token_do_login_e_aceita_e_devolve_tokens_novos()
    {
        string r1 = await EntrarAsync();
        _relogio.Agora = _login.AddMinutes(15);

        Result<AcessoConcedidoDto> resultado = await RenovarAsync(r1);

        Assert.True(resultado.IsSuccess);
        Assert.Equal(
            new AcessoConcedidoDto("A2", _relogio.Agora.AddMinutes(15), "R2", _login.AddHours(12), _usuario.Nome, _empresa.RazaoSocial),
            resultado.Value);
        Assert.Equal((_usuario, _relogio.Agora), _emissor.Emitidos[^1]);
        Assert.Equal(_gerador.CalcularHash("R2"), Assert.Single(_banco.Sessoes).HashDoTokenVigente);
    }

    [Fact]
    [Trait("CA", "CA-ID-69")]
    public async Task O_token_novo_tambem_renova()
    {
        string r2 = (await RenovarAsync(await EntrarAsync())).Value.TokenDeRenovacao;

        Assert.True((await RenovarAsync(r2)).IsSuccess);
    }

    [Fact]
    [Trait("CA", "CA-ID-65")]
    public async Task A_renovacao_e_aceita_ate_19h59_do_login_das_8h00()
    {
        string token = await RenovarACada15MinutosAte19h45Async();
        _relogio.Agora = _login.AddHours(12).AddMinutes(-1);

        Assert.True((await RenovarAsync(token)).IsSuccess);
    }

    [Fact]
    [Trait("CA", "CA-ID-66")]
    public async Task A_renovacao_e_recusada_as_20h00_do_login_das_8h00()
    {
        string token = await RenovarACada15MinutosAte19h45Async();
        int emitidos = _emissor.Emitidos.Count;
        _relogio.Agora = _login.AddHours(12);

        AssertSessaoEncerrada(await RenovarAsync(token));
        Assert.Equal(emitidos, _emissor.Emitidos.Count);
    }

    [Fact]
    [Trait("CA", "CA-ID-70")]
    [Trait("CA", "CA-ID-71")]
    public async Task O_token_ja_trocado_e_recusado_e_encerra_a_sessao_inteira()
    {
        string r1 = await EntrarAsync();
        string r2 = (await RenovarAsync(r1)).Value.TokenDeRenovacao;
        int emitidos = _emissor.Emitidos.Count;
        int gravacoes = _banco.Gravacoes;

        AssertSessaoEncerrada(await RenovarAsync(r1));
        Assert.True(Assert.Single(_banco.Sessoes).Encerrada);
        Assert.Equal(gravacoes + 1, _banco.Gravacoes);

        AssertSessaoEncerrada(await RenovarAsync(r2));
        Assert.Equal(emitidos, _emissor.Emitidos.Count);
    }

    [Fact]
    [Trait("CA", "CA-ID-72")]
    public async Task O_reuso_nao_muda_outra_sessao_do_mesmo_usuario()
    {
        string r1 = await EntrarAsync();
        string s1 = await EntrarAsync();
        await RenovarAsync(r1);
        await RenovarAsync(r1);

        Assert.True((await RenovarAsync(s1)).IsSuccess);
    }

    [Theory]
    [Trait("CA", "CA-ID-73")]
    [InlineData("valor-nunca-emitido")]
    [InlineData("")]
    [InlineData(null)]
    public async Task O_token_nunca_emitido_e_recusado(string? token)
    {
        await EntrarAsync();
        int emitidos = _emissor.Emitidos.Count;
        int gravacoes = _banco.Gravacoes;

        AssertSessaoEncerrada(await RenovarAsync(token));
        Assert.Equal(emitidos, _emissor.Emitidos.Count);
        Assert.Equal(gravacoes, _banco.Gravacoes);
    }

    [Theory]
    [Trait("CA", "CA-ID-74")]
    [Trait("CA", "CA-ID-75")]
    [Trait("CA", "CA-ID-76")]
    [InlineData(true, false, false, "O acesso da empresa está suspenso.")]
    [InlineData(false, true, false, "O acesso da empresa foi cancelado.")]
    [InlineData(false, false, true, "O usuário está bloqueado.")]
    public async Task Com_o_acesso_impedido_depois_do_login_a_renovacao_e_recusada_sem_trocar_o_token(
        bool empresaSuspensa, bool empresaCancelada, bool usuarioBloqueado, string mensagem)
    {
        string r1 = await EntrarAsync();
        Assert.True(!empresaSuspensa || _empresa.Suspender().IsSuccess);
        Assert.True(!empresaCancelada || _empresa.Cancelar().IsSuccess);
        Assert.True(!usuarioBloqueado || _usuario.Bloquear().IsSuccess);
        int emitidos = _emissor.Emitidos.Count;
        int gravacoes = _banco.Gravacoes;

        Result<AcessoConcedidoDto> resultado = await RenovarAsync(r1);

        Error erro = Assert.Single(resultado.Errors);
        Assert.Equal(mensagem, erro.Message);
        Assert.Equal(ErrorType.Forbidden, erro.Type);
        Assert.Equal(emitidos, _emissor.Emitidos.Count);
        Assert.Equal(gravacoes, _banco.Gravacoes);
        Assert.Equal(_gerador.CalcularHash(r1), Assert.Single(_banco.Sessoes).HashDoTokenVigente);
    }

    // RF-ID-02: o token é verificado antes da situação da empresa.
    [Fact]
    public async Task Com_o_token_ja_trocado_e_a_empresa_suspensa_a_mensagem_e_a_da_sessao_encerrada()
    {
        string r1 = await EntrarAsync();
        await RenovarAsync(r1);
        Assert.True(_empresa.Suspender().IsSuccess);

        AssertSessaoEncerrada(await RenovarAsync(r1));
        Assert.True(Assert.Single(_banco.Sessoes).Encerrada);
    }

    // D16: a renovação que perde a disputa é recusada sem token.
    [Fact]
    public async Task No_conflito_de_gravacao_a_renovacao_e_recusada_sem_token()
    {
        string r1 = await EntrarAsync();
        int emitidos = _emissor.Emitidos.Count;
        _banco.ConflitosAntesDeGravar = 1;

        AssertSessaoEncerrada(await RenovarAsync(r1));
        Assert.Equal(emitidos, _emissor.Emitidos.Count);
        Assert.False(Assert.Single(_banco.Sessoes).Encerrada);
    }

    private async Task<string> EntrarAsync() =>
        (await new FazerLoginHandler(_banco, _banco, _banco, _banco, _hash, _emissor, _gerador, _relogio)
            .ExecutarAsync(new FazerLoginCommand(Email, Senha), Cancelamento)).Value.TokenDeRenovacao;

    private Task<Result<AcessoConcedidoDto>> RenovarAsync(string? token) =>
        new RenovarSessaoHandler(_banco, _banco, _banco, _banco, _emissor, _gerador, _relogio)
            .ExecutarAsync(new RenovarSessaoCommand(token), Cancelamento);

    // Login às 8h00 e renovações às 8h15, 8h30, ..., 19h45: devolve o último token.
    private async Task<string> RenovarACada15MinutosAte19h45Async()
    {
        string token = await EntrarAsync();
        for (_relogio.Agora = _login.AddMinutes(15); _relogio.Agora <= _login.AddHours(11).AddMinutes(45); _relogio.Agora = _relogio.Agora.AddMinutes(15))
        {
            token = (await RenovarAsync(token)).Value.TokenDeRenovacao;
        }

        return token;
    }

    private static void AssertSessaoEncerrada(Result<AcessoConcedidoDto> resultado)
    {
        Error erro = Assert.Single(resultado.Errors);
        Assert.Equal(SessaoEncerrada, erro.Message);
        Assert.Equal(ErrorType.Unauthorized, erro.Type);
    }
}
