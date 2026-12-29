using ERP.Identidade.Application.Tests.Dubles;
using ERP.Identidade.Application.Usuarios;
using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Tests;

/// <summary>Mudança de situação do usuário (RN-ID-16; D7 e D10 da atividade 5.8) com dublês, sem banco: usuário achado pelo e-mail, uma gravação quando aceita e nenhuma quando recusada; as regras de situação são do domínio, testadas na 5.4 (D2).</summary>
public class SituacaoDoUsuarioTests
{
    private const string Email = "ana@empresa.com";
    private const string Bloquear = "bloquear";
    private const string Desbloquear = "desbloquear";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly BancoEmMemoria _banco = new();

    [Fact]
    [Trait("CA", "CA-ID-97")]
    public async Task O_bloqueio_do_usuario_ativo_grava_o_usuario_bloqueado()
    {
        Usuario usuario = GravarUsuario(SituacaoUsuario.Ativo);

        AssertAceito(await ExecutarAsync(Bloquear, " Ana@Empresa.com "), usuario, SituacaoUsuario.Bloqueado);
    }

    [Fact]
    [Trait("CA", "CA-ID-98")]
    public async Task O_desbloqueio_do_usuario_bloqueado_grava_o_usuario_ativo()
    {
        Usuario usuario = GravarUsuario(SituacaoUsuario.Bloqueado);

        AssertAceito(await ExecutarAsync(Desbloquear, Email), usuario, SituacaoUsuario.Ativo);
    }

    [Fact]
    [Trait("CA", "CA-ID-99")]
    public async Task O_bloqueio_do_usuario_ja_bloqueado_e_recusado_sem_gravar()
    {
        GravarUsuario(SituacaoUsuario.Bloqueado);

        AssertRecusado(await ExecutarAsync(Bloquear, Email), "O usuário já está bloqueado.");
    }

    [Fact]
    [Trait("CA", "CA-ID-100")]
    public async Task O_desbloqueio_do_usuario_ja_ativo_e_recusado_sem_gravar()
    {
        GravarUsuario(SituacaoUsuario.Ativo);

        AssertRecusado(await ExecutarAsync(Desbloquear, Email), "O usuário já está ativo.");
    }

    [Theory]
    [Trait("CA", "CA-ID-85")]
    [InlineData(Bloquear)]
    [InlineData(Desbloquear)]
    public async Task O_e_mail_sem_usuario_e_recusado_com_usuario_nao_encontrado(string operacao)
    {
        GravarUsuario(SituacaoUsuario.Ativo);

        AssertRecusado(await ExecutarAsync(operacao, "outro@empresa.com"), "O usuário não foi encontrado.");
    }

    // D10: o e-mail não informado recusa sem consultar o usuário; teste técnico, sem Trait.
    [Theory]
    [InlineData(Bloquear, null)]
    [InlineData(Bloquear, "   ")]
    [InlineData(Desbloquear, "")]
    public async Task Sem_o_e_mail_a_mudanca_e_recusada_com_e_mail_obrigatorio(string operacao, string? email)
    {
        GravarUsuario(SituacaoUsuario.Ativo);

        AssertRecusado(await ExecutarAsync(operacao, email), "O e-mail é obrigatório.");
        Assert.Empty(_banco.EmailsProcurados);
    }

    private Usuario GravarUsuario(SituacaoUsuario situacao)
    {
        Empresa empresa = Empresa.Cadastrar("12345678000195", "Empresa A Ltda").Value;
        Usuario usuario = Usuario.Cadastrar(empresa, "Ana Souza", Email, "hash-da-senha").Value;
        if (situacao == SituacaoUsuario.Bloqueado)
        {
            Assert.True(usuario.Bloquear().IsSuccess);
        }

        _banco.Empresas.Add(empresa);
        _banco.Usuarios.Add(usuario);
        return usuario;
    }

    private Task<Result> ExecutarAsync(string operacao, string? email) => operacao switch
    {
        Bloquear => new BloquearUsuarioHandler(_banco, _banco).ExecutarAsync(new BloquearUsuarioCommand(email), Cancelamento),
        Desbloquear => new DesbloquearUsuarioHandler(_banco, _banco).ExecutarAsync(new DesbloquearUsuarioCommand(email), Cancelamento),
        _ => throw new ArgumentOutOfRangeException(nameof(operacao), operacao, "Operação desconhecida."),
    };

    private void AssertAceito(Result resultado, Usuario usuario, SituacaoUsuario situacao)
    {
        Assert.True(resultado.IsSuccess);
        Assert.Equal(situacao, usuario.Situacao);
        Assert.Equal(1, _banco.Gravacoes);
    }

    private void AssertRecusado(Result resultado, string mensagem)
    {
        Assert.Equal(mensagem, Assert.Single(resultado.Errors).Message);
        Assert.Equal(0, _banco.Gravacoes);
    }
}
