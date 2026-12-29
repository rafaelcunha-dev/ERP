using ERP.Identidade.Application.Login;
using ERP.Identidade.Application.Renovacao;
using ERP.Identidade.Application.Tests.Dubles;
using ERP.Identidade.Application.Usuarios;
using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Tests;

/// <summary>Redefinição de senha (RN-ID-17; D7, D8 e D10 da atividade 5.8) com dublês, sem banco: o efeito no login e na renovação, pelos handlers reais; a forma da senha é do domínio, testada na 5.4 (D2).</summary>
public class RedefinirSenhaHandlerTests
{
    private const string Email = "ana@empresa.com";
    private const string SenhaAnterior = "cavalo bateria grampo";
    private const string SenhaNova = "ponte azul janela verde";

    private static readonly DateTimeOffset _agora = new(2026, 12, 28, 8, 0, 0, TimeSpan.FromHours(-3));

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly BancoEmMemoria _banco = new();
    private readonly HashDeSenhaDeTeste _hash = new();
    private readonly EmissorDeTeste _emissor = new();
    private readonly GeradorDeTeste _gerador = new();
    private readonly RelogioDeTeste _relogio = new(_agora);
    private readonly Usuario _usuario;
    private readonly Usuario _outro;

    public RedefinirSenhaHandlerTests()
    {
        Empresa empresa = Empresa.Cadastrar("12345678000195", "Empresa A Ltda").Value;
        _usuario = Usuario.Cadastrar(empresa, "Ana Souza", Email, HashDeSenhaDeTeste.HashDe(SenhaAnterior)).Value;
        _outro = Usuario.Cadastrar(empresa, "Bia Lima", "bia@empresa.com", HashDeSenhaDeTeste.HashDe(SenhaAnterior)).Value;
        _banco.Empresas.Add(empresa);
        _banco.Usuarios.AddRange(_usuario, _outro);
    }

    [Fact]
    [Trait("CA", "CA-ID-101")]
    public async Task Depois_da_redefinicao_o_login_com_a_senha_nova_e_aceito()
    {
        Assert.True((await RedefinirAsync(Email, SenhaNova)).IsSuccess);
        Assert.Equal(1, _banco.Gravacoes);

        Assert.True((await EntrarAsync(Email, SenhaNova)).IsSuccess);
    }

    [Fact]
    [Trait("CA", "CA-ID-102")]
    public async Task Depois_da_redefinicao_o_login_com_a_senha_anterior_e_recusado()
    {
        await RedefinirAsync(Email, SenhaNova);

        Assert.Equal("E-mail ou senha inválidos.", Assert.Single((await EntrarAsync(Email, SenhaAnterior)).Errors).Message);
    }

    [Fact]
    [Trait("CA", "CA-ID-103")]
    public async Task A_senha_nova_fora_das_regras_e_recusada_e_a_anterior_continua_valendo()
    {
        AssertRecusado(await RedefinirAsync(Email, "senha14caracts"), "A senha tem no mínimo 15 caracteres.");

        Assert.True((await EntrarAsync(Email, SenhaAnterior)).IsSuccess);
    }

    [Fact]
    [Trait("CA", "CA-ID-104")]
    public async Task A_redefinicao_encerra_cada_sessao_do_usuario()
    {
        string r1 = (await EntrarAsync(Email, SenhaAnterior)).Value.TokenDeRenovacao;
        string s1 = (await EntrarAsync(Email, SenhaAnterior)).Value.TokenDeRenovacao;

        await RedefinirAsync(Email, SenhaNova);

        Assert.Equal("Sessão encerrada. Entre novamente.", Assert.Single((await RenovarAsync(r1)).Errors).Message);
        Assert.Equal("Sessão encerrada. Entre novamente.", Assert.Single((await RenovarAsync(s1)).Errors).Message);
    }

    [Fact]
    [Trait("CA", "CA-ID-106")]
    public async Task O_usuario_bloqueado_tem_a_senha_redefinida_e_continua_bloqueado()
    {
        Assert.True(_usuario.Bloquear().IsSuccess);

        Assert.True((await RedefinirAsync(Email, SenhaNova)).IsSuccess);

        Assert.Equal(SituacaoUsuario.Bloqueado, _usuario.Situacao);
        Assert.Equal(HashDeSenhaDeTeste.HashDe(SenhaNova), _usuario.HashDaSenha);
    }

    [Fact]
    [Trait("CA", "CA-ID-85")]
    public async Task O_e_mail_sem_usuario_e_recusado_com_usuario_nao_encontrado()
    {
        AssertRecusado(await RedefinirAsync("outro@empresa.com", SenhaNova), "O usuário não foi encontrado.");
    }

    // D8: as sessões de outro usuário não mudam; teste técnico, sem Trait.
    [Fact]
    public async Task A_redefinicao_nao_encerra_a_sessao_de_outro_usuario()
    {
        string daBia = (await EntrarAsync("bia@empresa.com", SenhaAnterior)).Value.TokenDeRenovacao;

        await RedefinirAsync(Email, SenhaNova);

        Assert.True((await RenovarAsync(daBia)).IsSuccess);
    }

    // D10: o e-mail não informado recusa sem consultar o usuário; teste técnico, sem Trait.
    [Fact]
    public async Task Sem_o_e_mail_a_redefinicao_e_recusada_com_e_mail_obrigatorio()
    {
        AssertRecusado(await RedefinirAsync("  ", SenhaNova), "O e-mail é obrigatório.");
        Assert.Empty(_banco.EmailsProcurados);
    }

    private Task<Result> RedefinirAsync(string email, string senha) =>
        new RedefinirSenhaHandler(_banco, _banco, _banco, _hash, _relogio)
            .ExecutarAsync(new RedefinirSenhaCommand(email, senha), Cancelamento);

    private Task<Result<AcessoConcedidoDto>> EntrarAsync(string email, string senha) =>
        new FazerLoginHandler(_banco, _banco, _banco, _banco, _hash, _emissor, _gerador, _relogio)
            .ExecutarAsync(new FazerLoginCommand(email, senha), Cancelamento);

    private Task<Result<AcessoConcedidoDto>> RenovarAsync(string token) =>
        new RenovarSessaoHandler(_banco, _banco, _banco, _banco, _emissor, _gerador, _relogio)
            .ExecutarAsync(new RenovarSessaoCommand(token), Cancelamento);

    // Nada gravado; a senha do usuário é a anterior.
    private void AssertRecusado(Result resultado, string mensagem)
    {
        Assert.Equal(mensagem, Assert.Single(resultado.Errors).Message);
        Assert.Equal(0, _banco.Gravacoes);
        Assert.Equal(HashDeSenhaDeTeste.HashDe(SenhaAnterior), _usuario.HashDaSenha);
    }
}
