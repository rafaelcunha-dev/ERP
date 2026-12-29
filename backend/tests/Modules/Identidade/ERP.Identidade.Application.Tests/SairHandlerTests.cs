using ERP.Identidade.Application.Login;
using ERP.Identidade.Application.Renovacao;
using ERP.Identidade.Application.Saida;
using ERP.Identidade.Application.Tests.Dubles;
using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Tests;

/// <summary>Saída (RF-ID-03; D17) com dublês, sem banco: encerra a sessão do token, sempre com sucesso, sem mudar as outras.</summary>
public class SairHandlerTests
{
    private const string Email = "ana@empresa.com";
    private const string Senha = "cavalo bateria grampo";

    private static readonly DateTimeOffset _login = new(2026, 12, 28, 8, 0, 0, TimeSpan.FromHours(-3));

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly BancoEmMemoria _banco = new();
    private readonly EmissorDeTeste _emissor = new();
    private readonly GeradorDeTeste _gerador = new();
    private readonly RelogioDeTeste _relogio = new(_login);

    public SairHandlerTests()
    {
        Empresa empresa = Empresa.Cadastrar("12.345.678/0001-95", "Empresa A Ltda").Value;
        _banco.Empresas.Add(empresa);
        _banco.Usuarios.Add(Usuario.Cadastrar(empresa, "Ana Souza", Email, HashDeSenhaDeTeste.HashDe(Senha)).Value);
    }

    [Fact]
    [Trait("CA", "CA-ID-77")]
    public async Task A_saida_encerra_a_sessao_e_o_token_deixa_de_renovar()
    {
        string r1 = await EntrarAsync();
        int gravacoes = _banco.Gravacoes;

        Assert.True((await SairAsync(r1)).IsSuccess);

        Assert.True(Assert.Single(_banco.Sessoes).Encerrada);
        Assert.Equal(gravacoes + 1, _banco.Gravacoes);
        Assert.Equal("Sessão encerrada. Entre novamente.", Assert.Single((await RenovarAsync(r1)).Errors).Message);
    }

    [Fact]
    [Trait("CA", "CA-ID-78")]
    public async Task A_saida_nao_muda_outra_sessao_do_mesmo_usuario()
    {
        string r1 = await EntrarAsync();
        string s1 = await EntrarAsync();

        await SairAsync(r1);

        Assert.True((await RenovarAsync(s1)).IsSuccess);
    }

    [Theory]
    [Trait("CA", "CA-ID-79")]
    [InlineData("valor-nunca-emitido")]
    [InlineData("")]
    [InlineData(null)]
    public async Task A_saida_com_um_token_nunca_emitido_responde_sucesso_sem_mudar_nada(string? token)
    {
        await EntrarAsync();
        int gravacoes = _banco.Gravacoes;

        Assert.True((await SairAsync(token)).IsSuccess);

        Assert.Equal(gravacoes, _banco.Gravacoes);
        Assert.False(Assert.Single(_banco.Sessoes).Encerrada);
    }

    [Fact]
    [Trait("CA", "CA-ID-79")]
    public async Task A_saida_com_o_token_de_uma_sessao_vencida_ou_ja_encerrada_responde_sucesso_sem_gravar()
    {
        string vencida = await EntrarAsync();
        string encerrada = await EntrarAsync();
        await SairAsync(encerrada);
        int gravacoes = _banco.Gravacoes;
        _relogio.Agora = _login.AddHours(12);

        Assert.True((await SairAsync(vencida)).IsSuccess);
        Assert.True((await SairAsync(encerrada)).IsSuccess);

        Assert.Equal(gravacoes, _banco.Gravacoes);
        Assert.False(_banco.Sessoes[0].Encerrada);
    }

    // D17: o token já trocado também identifica a sessão.
    [Fact]
    public async Task A_saida_com_um_token_ja_trocado_encerra_a_sessao()
    {
        string r1 = await EntrarAsync();
        await RenovarAsync(r1);

        await SairAsync(r1);

        Assert.True(Assert.Single(_banco.Sessoes).Encerrada);
    }

    // D17: o conflito com uma renovação não escapa da saída. Em memória não há o descarte do EF Core, por isso o
    // encerramento pela segunda tentativa é provado no banco (RenovacaoESaidaTests).
    [Fact]
    public async Task No_conflito_de_gravacao_a_saida_responde_sucesso()
    {
        string r1 = await EntrarAsync();
        _banco.ConflitosAntesDeGravar = 1;

        Assert.True((await SairAsync(r1)).IsSuccess);
    }

    private async Task<string> EntrarAsync() =>
        (await new FazerLoginHandler(_banco, _banco, _banco, _banco, new HashDeSenhaDeTeste(), _emissor, _gerador, _relogio)
            .ExecutarAsync(new FazerLoginCommand(Email, Senha), Cancelamento)).Value.TokenDeRenovacao;

    private Task<Result<AcessoConcedidoDto>> RenovarAsync(string token) =>
        new RenovarSessaoHandler(_banco, _banco, _banco, _banco, _emissor, _gerador, _relogio)
            .ExecutarAsync(new RenovarSessaoCommand(token), Cancelamento);

    private Task<Result> SairAsync(string? token) =>
        new SairHandler(_banco, _banco, _gerador, _relogio).ExecutarAsync(new SairCommand(token), Cancelamento);
}
