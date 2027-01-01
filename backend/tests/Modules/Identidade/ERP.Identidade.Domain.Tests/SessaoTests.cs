using ERP.SharedKernel;

namespace ERP.Identidade.Domain.Tests;

public class SessaoTests
{
    private static readonly DateTimeOffset _login = new(2026, 12, 28, 8, 0, 0, TimeSpan.FromHours(-3));

    private static readonly Error _encerrada =
        new("Sessao.Encerrada", "Sessão encerrada. Entre novamente.", ErrorType.Unauthorized);

    // Abertura (RN-ID-11): cada login abre uma sessão própria, com o hash do primeiro token (D6).

    [Fact]
    public void Abertura_guarda_o_usuario_o_instante_e_o_token()
    {
        Usuario usuario = UsuarioTests.CadastrarValido();

        Sessao sessao = Sessao.Abrir(usuario, "R1", _login);

        Assert.NotEqual(Guid.Empty, sessao.Id);
        Assert.Equal(usuario.Id, sessao.UsuarioId);
        Assert.Equal(_login, sessao.AbertaEm);
        Assert.Equal(_login.AddHours(12), sessao.ExpiraEm);
        Assert.Equal("R1", sessao.HashDoTokenVigente);
        Assert.False(sessao.Encerrada);
    }

    [Fact]
    public void Usuario_nulo_e_erro_de_programacao() =>
        Assert.Throws<ArgumentNullException>(() => Sessao.Abrir(null!, "R1", _login));

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Hash_vazio_na_abertura_e_erro_de_programacao(string hash) =>
        Assert.Throws<ArgumentException>(() => Sessao.Abrir(UsuarioTests.CadastrarValido(), hash, _login));

    // Prazo (RN-ID-11): 12 horas desde o login; a renovação não estende o prazo.

    [Fact]
    [Trait("CA", "CA-ID-65")]
    public void Renovacao_as_19h59_e_aceita()
    {
        Sessao sessao = Abrir();
        string vigente = RenovarACada15MinutosAte19h45(sessao);

        Assert.True(sessao.Renovar(vigente, "R-19h59", _login.AddHours(11).AddMinutes(59)).IsSuccess);
        Assert.Equal("R-19h59", sessao.HashDoTokenVigente);
    }

    [Fact]
    [Trait("CA", "CA-ID-66")]
    public void Renovacao_as_20h00_e_recusada_sem_efeito()
    {
        Sessao sessao = Abrir();
        string vigente = RenovarACada15MinutosAte19h45(sessao);

        AssertRecusadoSemEfeito(sessao, sessao.Renovar(vigente, "R-20h00", _login.AddHours(12)), vigente, false);
    }

    // Rotação (RF-ID-02): o token usado deixa de valer, e o novo passa a ser o vigente.

    [Fact]
    [Trait("CA", "CA-ID-68")]
    public void Renovacao_com_o_token_vigente_troca_o_token()
    {
        Sessao sessao = Abrir();

        Assert.True(sessao.Renovar("R1", "R2", _login.AddMinutes(15)).IsSuccess);
        Assert.Equal("R2", sessao.HashDoTokenVigente);
        Assert.False(sessao.Encerrada);
    }

    [Fact]
    [Trait("CA", "CA-ID-69")]
    public void Token_novo_renova_de_novo()
    {
        Sessao sessao = AbrirERenovarDeR1ParaR2();

        Assert.True(sessao.Renovar("R2", "R3", _login.AddMinutes(30)).IsSuccess);
        Assert.Equal("R3", sessao.HashDoTokenVigente);
    }

    // Reúso (RN-ID-12): o token já trocado encerra a sessão inteira.

    [Fact]
    [Trait("CA", "CA-ID-70")]
    public void Token_ja_trocado_e_recusado_e_encerra_a_sessao()
    {
        Sessao sessao = AbrirERenovarDeR1ParaR2();

        AssertRecusado(sessao.Renovar("R1", "R3", _login.AddMinutes(30)));
        Assert.True(sessao.Encerrada);
        Assert.Equal("R2", sessao.HashDoTokenVigente);
    }

    [Fact]
    [Trait("CA", "CA-ID-71")]
    public void Depois_do_reuso_o_token_vigente_e_recusado()
    {
        Sessao sessao = AbrirERenovarDeR1ParaR2();
        AssertRecusado(sessao.Renovar("R1", "R3", _login.AddMinutes(30)));

        AssertRecusadoSemEfeito(sessao, sessao.Renovar("R2", "R4", _login.AddMinutes(31)), "R2", true);
    }

    [Fact]
    [Trait("CA", "CA-ID-72")]
    public void Reuso_numa_sessao_nao_muda_outra_sessao_do_usuario()
    {
        Usuario usuario = UsuarioTests.CadastrarValido();
        Sessao sessao = Sessao.Abrir(usuario, "R1", _login);
        Sessao outra = Sessao.Abrir(usuario, "S1", _login);
        Assert.True(sessao.Renovar("R1", "R2", _login.AddMinutes(15)).IsSuccess);
        AssertRecusado(sessao.Renovar("R1", "R3", _login.AddMinutes(30)));

        Assert.True(outra.Renovar("S1", "S2", _login.AddMinutes(31)).IsSuccess);
    }

    // RN-ID-13: um token que não é desta sessão é recusado, sem encerrá-la; achar a sessão pelo token é do caso de uso (D6).
    [Fact]
    [Trait("CA", "CA-ID-73")]
    public void Token_que_nao_e_da_sessao_e_recusado_sem_efeito()
    {
        Sessao sessao = Abrir();

        AssertRecusadoSemEfeito(sessao, sessao.Renovar("X1", "R2", _login.AddMinutes(15)), "R1", false);
    }

    [Fact]
    public void Hash_novo_vazio_e_erro_de_programacao() =>
        Assert.Throws<ArgumentException>(() => Abrir().Renovar("R1", " ", _login.AddMinutes(15)));

    // Encerramento: saída (RF-ID-03) e redefinição de senha (RN-ID-17).

    [Fact]
    [Trait("CA", "CA-ID-77")]
    public void Depois_da_saida_o_token_e_recusado()
    {
        Sessao sessao = Abrir();

        sessao.Encerrar();

        AssertRecusadoSemEfeito(sessao, sessao.Renovar("R1", "R2", _login.AddMinutes(15)), "R1", true);
    }

    [Fact]
    [Trait("CA", "CA-ID-78")]
    public void Saida_de_uma_sessao_nao_muda_outra_sessao_do_usuario()
    {
        Usuario usuario = UsuarioTests.CadastrarValido();
        Sessao sessao = Sessao.Abrir(usuario, "R1", _login);
        Sessao outra = Sessao.Abrir(usuario, "S1", _login);

        sessao.Encerrar();

        Assert.True(outra.Renovar("S1", "S2", _login.AddMinutes(15)).IsSuccess);
    }

    [Fact]
    [Trait("CA", "CA-ID-79")]
    public void Encerrar_uma_sessao_ja_encerrada_nao_muda_nada()
    {
        Sessao sessao = Abrir();
        sessao.Encerrar();

        sessao.Encerrar();

        Assert.True(sessao.Encerrada);
        Assert.Equal("R1", sessao.HashDoTokenVigente);
    }

    [Fact]
    [Trait("CA", "CA-ID-104")]
    public void Sessoes_encerradas_pela_redefinicao_recusam_a_renovacao()
    {
        Usuario usuario = UsuarioTests.CadastrarValido();
        Sessao sessao = Sessao.Abrir(usuario, "R1", _login);
        Sessao outra = Sessao.Abrir(usuario, "S1", _login);

        sessao.Encerrar();
        outra.Encerrar();

        AssertRecusadoSemEfeito(sessao, sessao.Renovar("R1", "R2", _login.AddMinutes(15)), "R1", true);
        AssertRecusadoSemEfeito(outra, outra.Renovar("S1", "S2", _login.AddMinutes(15)), "S1", true);
    }

    private static Sessao Abrir() => Sessao.Abrir(UsuarioTests.CadastrarValido(), "R1", _login);

    private static Sessao AbrirERenovarDeR1ParaR2()
    {
        Sessao sessao = Abrir();
        Assert.True(sessao.Renovar("R1", "R2", _login.AddMinutes(15)).IsSuccess);
        return sessao;
    }

    // Renova às 8h15, 8h30, ..., 19h45 (47 renovações) e devolve o token vigente.
    private static string RenovarACada15MinutosAte19h45(Sessao sessao)
    {
        string vigente = "R1";
        for (int i = 1; i <= 47; i++)
        {
            string novo = $"R{i + 1}";
            Assert.True(sessao.Renovar(vigente, novo, _login.AddMinutes(15 * i)).IsSuccess);
            vigente = novo;
        }

        return vigente;
    }

    private static void AssertRecusado(Result resultado)
    {
        Assert.True(resultado.IsFailure);
        Assert.Equal([_encerrada], resultado.Errors);
    }

    // Recusa sem efeito (D9 da atividade 5.4): nenhum token é emitido, e a sessão continua como antes da operação.
    private static void AssertRecusadoSemEfeito(Sessao sessao, Result resultado, string hashVigenteAnterior, bool encerradaAnterior)
    {
        AssertRecusado(resultado);
        Assert.Equal(hashVigenteAnterior, sessao.HashDoTokenVigente);
        Assert.Equal(encerradaAnterior, sessao.Encerrada);
    }
}
