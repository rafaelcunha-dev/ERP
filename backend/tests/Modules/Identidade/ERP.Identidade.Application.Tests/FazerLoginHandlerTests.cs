using ERP.Identidade.Application.Login;
using ERP.Identidade.Application.Tests.Dubles;
using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Tests;

/// <summary>Login (RF-ID-01, RN-ID-09 e RN-ID-10) com dublês, sem banco: ordem das verificações, mensagens e nada emitido nem gravado nas recusas.</summary>
public class FazerLoginHandlerTests
{
    private const string Email = "ana@empresa.com";
    private const string Senha = "cavalo bateria grampo";
    private const string CredenciaisInvalidas = "E-mail ou senha inválidos.";

    private static readonly DateTimeOffset _agora = new(2026, 12, 28, 8, 0, 0, TimeSpan.FromHours(-3));

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly BancoEmMemoria _banco = new();
    private readonly HashDeSenhaDeTeste _hash = new();
    private readonly EmissorDeTeste _emissor = new();
    private readonly GeradorDeTeste _gerador = new();

    [Fact]
    [Trait("CA", "CA-ID-45")]
    public async Task Login_com_os_dados_certos_e_aceito_abre_a_sessao_e_devolve_os_tokens()
    {
        (Empresa empresa, Usuario usuario) = Cadastrar();

        Result<AcessoConcedidoDto> resultado = await Entrar(Email, Senha);

        Assert.True(resultado.IsSuccess);
        Assert.Equal(
            new AcessoConcedidoDto("A1", _agora.AddMinutes(15), "R1", _agora.AddHours(12), usuario.Nome, empresa.RazaoSocial),
            resultado.Value);
        Assert.Equal((usuario, _agora), Assert.Single(_emissor.Emitidos));
        Sessao sessao = Assert.Single(_banco.Sessoes);
        Assert.Equal(usuario.Id, sessao.UsuarioId);
        Assert.Equal(_gerador.CalcularHash("R1"), sessao.HashDoTokenVigente);
        Assert.Equal(_agora, sessao.AbertaEm);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-ID-46")]
    public async Task O_email_e_procurado_sem_os_espacos_das_pontas()
    {
        Cadastrar();

        Result<AcessoConcedidoDto> resultado = await Entrar(" Ana@Empresa.com ", Senha);

        Assert.True(resultado.IsSuccess);
        Assert.Equal("Ana@Empresa.com", Assert.Single(_banco.EmailsProcurados));
    }

    [Theory]
    [Trait("CA", "CA-ID-47")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Sem_email_o_login_e_recusado_sem_consulta(string? email)
    {
        Cadastrar();

        Result<AcessoConcedidoDto> resultado = await Entrar(email, Senha);

        Assert.Equal("O e-mail é obrigatório.", Assert.Single(resultado.Errors).Message);
        Assert.Empty(_banco.EmailsProcurados);
        AssertNadaEmitidoNemGravado();
    }

    [Theory]
    [Trait("CA", "CA-ID-48")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Sem_senha_o_login_e_recusado_sem_consulta(string? senha)
    {
        Cadastrar();

        Result<AcessoConcedidoDto> resultado = await Entrar(Email, senha);

        Assert.Equal("A senha é obrigatória.", Assert.Single(resultado.Errors).Message);
        Assert.Empty(_banco.EmailsProcurados);
        AssertNadaEmitidoNemGravado();
    }

    [Fact]
    [Trait("CA", "CA-ID-47")]
    [Trait("CA", "CA-ID-48")]
    public async Task Sem_email_e_sem_senha_os_dois_erros_saem_juntos()
    {
        Result<AcessoConcedidoDto> resultado = await Entrar(null, null);

        Assert.Equal(["O e-mail é obrigatório.", "A senha é obrigatória."], resultado.Errors.Select(e => e.Message));
        AssertNadaEmitidoNemGravado();
    }

    [Theory]
    [Trait("CA", "CA-ID-49")]
    [Trait("CA", "CA-ID-50")]
    [Trait("CA", "CA-ID-51")]
    [InlineData("cavalo bateria grampa")]
    [InlineData("Cavalo Bateria Grampo")]
    [InlineData("cavalo bateria grampo ")]
    public async Task Com_a_senha_errada_o_login_e_recusado(string senha)
    {
        Cadastrar();

        Result<AcessoConcedidoDto> resultado = await Entrar(Email, senha);

        AssertRecusado(resultado, CredenciaisInvalidas, ErrorType.Unauthorized);
        AssertNadaEmitidoNemGravado();
    }

    [Fact]
    [Trait("CA", "CA-ID-52")]
    public async Task Com_o_email_inexistente_a_recusa_e_igual_a_da_senha_errada()
    {
        Cadastrar();
        Error senhaErrada = Assert.Single((await Entrar(Email, "cavalo bateria grampa")).Errors);

        Result<AcessoConcedidoDto> resultado = await Entrar("outro@empresa.com", Senha);

        Assert.Equal(senhaErrada, Assert.Single(resultado.Errors));
        AssertNadaEmitidoNemGravado();
    }

    // D13: a igualdade do tempo vem do custo da conferência simulada, provado no HashDeSenhaTests.
    [Fact]
    [Trait("CA", "CA-ID-53")]
    public async Task Com_o_email_inexistente_a_senha_passa_por_uma_conferencia()
    {
        Cadastrar();

        await Entrar("outro@empresa.com", Senha);

        Assert.Equal(Senha, Assert.Single(_hash.Simuladas));
        Assert.Empty(_hash.Conferidas);
    }

    [Fact]
    [Trait("CA", "CA-ID-54")]
    public async Task Com_a_senha_errada_a_situacao_da_empresa_e_do_usuario_nao_e_revelada()
    {
        Cadastrar(empresaSuspensa: true, usuarioBloqueado: true);

        Result<AcessoConcedidoDto> resultado = await Entrar(Email, "cavalo bateria grampa");

        AssertRecusado(resultado, CredenciaisInvalidas, ErrorType.Unauthorized);
        AssertNadaEmitidoNemGravado();
    }

    [Theory]
    [Trait("CA", "CA-ID-55")]
    [Trait("CA", "CA-ID-56")]
    [Trait("CA", "CA-ID-57")]
    [Trait("CA", "CA-ID-58")]
    [InlineData(true, false, false, "O acesso da empresa está suspenso.")]
    [InlineData(false, true, false, "O acesso da empresa foi cancelado.")]
    [InlineData(false, false, true, "O usuário está bloqueado.")]
    [InlineData(true, false, true, "O acesso da empresa está suspenso.")]
    public async Task Com_o_acesso_impedido_o_login_e_recusado_com_a_mensagem_da_situacao(
        bool empresaSuspensa, bool empresaCancelada, bool usuarioBloqueado, string mensagem)
    {
        Cadastrar(empresaSuspensa, empresaCancelada, usuarioBloqueado);

        Result<AcessoConcedidoDto> resultado = await Entrar(Email, Senha);

        AssertRecusado(resultado, mensagem, ErrorType.Forbidden);
        AssertNadaEmitidoNemGravado();
    }

    private (Empresa Empresa, Usuario Usuario) Cadastrar(
        bool empresaSuspensa = false, bool empresaCancelada = false, bool usuarioBloqueado = false)
    {
        Empresa empresa = Empresa.Cadastrar("12.345.678/0001-95", "Empresa A Ltda").Value;
        Usuario usuario = Usuario.Cadastrar(empresa, "Ana Souza", Email, HashDeSenhaDeTeste.HashDe(Senha)).Value;
        Assert.True(!empresaSuspensa || empresa.Suspender().IsSuccess);
        Assert.True(!empresaCancelada || empresa.Cancelar().IsSuccess);
        Assert.True(!usuarioBloqueado || usuario.Bloquear().IsSuccess);
        _banco.Empresas.Add(empresa);
        _banco.Usuarios.Add(usuario);
        return (empresa, usuario);
    }

    private Task<Result<AcessoConcedidoDto>> Entrar(string? email, string? senha) =>
        new FazerLoginHandler(_banco, _banco, _banco, _banco, _hash, _emissor, _gerador, new RelogioDeTeste(_agora))
            .ExecutarAsync(new FazerLoginCommand(email, senha), Cancelamento);

    private static void AssertRecusado(Result<AcessoConcedidoDto> resultado, string mensagem, ErrorType tipo)
    {
        Error erro = Assert.Single(resultado.Errors);
        Assert.Equal(mensagem, erro.Message);
        Assert.Equal(tipo, erro.Type);
    }

    private void AssertNadaEmitidoNemGravado()
    {
        Assert.Empty(_emissor.Emitidos);
        Assert.Equal(0, _gerador.Gerados);
        Assert.Empty(_banco.Sessoes);
        Assert.Equal(0, _banco.Gravacoes);
    }
}
