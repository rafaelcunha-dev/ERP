using ERP.SharedKernel;

namespace ERP.Identidade.Domain.Tests;

public class UsuarioTests
{
    private const string NomeValido = "Maria Silva";
    private const string EmailValido = "ana@empresa.com";
    private const string HashDaSenha = "hash-da-senha";

    // Cadastro: empresa (RN-ID-06 · INV-ID-01), situação inicial (RN-ID-08) e hash da senha (D4).

    [Fact]
    [Trait("CA", "CA-ID-36")]
    public void Usuario_pertence_a_empresa_do_cadastro()
    {
        Empresa empresa = EmpresaTests.CadastrarValida();

        Assert.Equal(empresa.Id, Cadastrar(empresa).Value.EmpresaId);
    }

    [Fact]
    [Trait("CA", "CA-ID-44")]
    public void Usuario_nasce_ativo_com_id_e_com_o_hash_da_senha()
    {
        Usuario usuario = CadastrarValido();

        Assert.Equal(SituacaoUsuario.Ativo, usuario.Situacao);
        Assert.NotEqual(Guid.Empty, usuario.Id);
        Assert.Equal(HashDaSenha, usuario.HashDaSenha);
    }

    // INV-ID-01: nenhuma operação troca a empresa do usuário.
    [Fact]
    public void Empresa_do_usuario_nao_tem_setter() =>
        Assert.Null(typeof(Usuario).GetProperty(nameof(Usuario.EmpresaId))!.SetMethod);

    [Fact]
    [Trait("CA", "CA-ID-95")]
    public void Empresa_suspensa_recebe_usuarios() =>
        Assert.True(Cadastrar(EmpresaTests.CadastrarNaSituacao(SituacaoEmpresa.Suspensa)).IsSuccess);

    [Fact]
    [Trait("CA", "CA-ID-96")]
    public void Empresa_cancelada_nao_recebe_usuarios() =>
        AssertRecusado(Cadastrar(EmpresaTests.CadastrarNaSituacao(SituacaoEmpresa.Cancelada)),
            new Error("Usuario.Empresa.Cancelada", "A empresa está cancelada e não recebe usuários novos."));

    [Fact]
    public void Cadastro_com_varios_campos_invalidos_devolve_um_erro_de_cada() =>
        AssertRecusado(
            Usuario.Cadastrar(EmpresaTests.CadastrarNaSituacao(SituacaoEmpresa.Cancelada), null, "ana.empresa.com", HashDaSenha),
            new Error("Usuario.Empresa.Cancelada", "A empresa está cancelada e não recebe usuários novos."),
            new Error("Usuario.Nome.Obrigatorio", "O nome é obrigatório."),
            new Error("Usuario.Email.FormatoInvalido", "O e-mail não está num formato válido."));

    [Fact]
    public void Empresa_nula_e_erro_de_programacao() =>
        Assert.Throws<ArgumentNullException>(() => Usuario.Cadastrar(null!, NomeValido, EmailValido, HashDaSenha));

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Hash_vazio_e_erro_de_programacao(string hash) =>
        Assert.Throws<ArgumentException>(() => Usuario.Cadastrar(EmpresaTests.CadastrarValida(), NomeValido, EmailValido, hash));

    // Nome (RN-ID-04).

    [Theory]
    [Trait("CA", "CA-ID-19")]
    [Trait("CA", "CA-ID-22")]
    [InlineData(3)]
    [InlineData(150)]
    public void Nome_no_limite_do_tamanho_e_aceito(int tamanho)
    {
        string nome = new('A', tamanho);

        Assert.Equal(nome, Cadastrar(nome: nome).Value.Nome);
    }

    [Fact]
    [Trait("CA", "CA-ID-24")]
    public void Nome_e_guardado_normalizado() =>
        Assert.Equal("Maria Silva", Cadastrar(nome: "  Maria   Silva  ").Value.Nome);

    [Theory]
    [Trait("CA", "CA-ID-20")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Nome_nao_informado_e_recusado(string? nome) =>
        AssertRecusado(Cadastrar(nome: nome), new Error("Usuario.Nome.Obrigatorio", "O nome é obrigatório."));

    [Fact]
    [Trait("CA", "CA-ID-21")]
    public void Nome_com_2_caracteres_e_recusado() =>
        AssertRecusado(Cadastrar(nome: "Jo"), new Error("Usuario.Nome.TamanhoMinimo", "O nome tem no mínimo 3 caracteres."));

    [Fact]
    [Trait("CA", "CA-ID-23")]
    public void Nome_com_151_caracteres_e_recusado() =>
        AssertRecusado(Cadastrar(nome: new string('A', 151)),
            new Error("Usuario.Nome.TamanhoMaximo", "O nome tem no máximo 150 caracteres."));

    // E-mail (RN-ID-05); a unicidade é verificada fora do domínio.

    [Fact]
    [Trait("CA", "CA-ID-25")]
    public void Email_e_guardado_sem_os_espacos_das_pontas() =>
        Assert.Equal("ana@empresa.com", Cadastrar(email: " ana@empresa.com ").Value.Email);

    [Fact]
    [Trait("CA", "CA-ID-26")]
    public void Email_e_guardado_como_informado() =>
        Assert.Equal("Ana.Silva@Empresa.com.br", Cadastrar(email: "Ana.Silva@Empresa.com.br").Value.Email);

    [Fact]
    [Trait("CA", "CA-ID-27")]
    public void Email_com_80_caracteres_e_aceito()
    {
        string email = new string('a', 68) + "@empresa.com";

        Assert.Equal(email, Cadastrar(email: email).Value.Email);
    }

    [Fact]
    [Trait("CA", "CA-ID-28")]
    public void Email_com_81_caracteres_e_recusado() =>
        AssertRecusado(Cadastrar(email: new string('a', 69) + "@empresa.com"),
            new Error("Usuario.Email.TamanhoMaximo", "O e-mail tem no máximo 80 caracteres."));

    [Theory]
    [Trait("CA", "CA-ID-29")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Email_nao_informado_e_recusado(string? email) =>
        AssertRecusado(Cadastrar(email: email), new Error("Usuario.Email.Obrigatorio", "O e-mail é obrigatório."));

    [Theory]
    [Trait("CA", "CA-ID-30")]
    [InlineData("ana.empresa.com")]
    [InlineData("ana@x@empresa.com")]
    [InlineData("@empresa.com")]
    [InlineData("ana@empresa")]
    [InlineData("ana@.empresa.com")]
    [InlineData("ana@empresa.com.")]
    [InlineData("ana silva@empresa.com")]
    public void Email_fora_do_formato_e_recusado(string email) =>
        AssertRecusado(Cadastrar(email: email),
            new Error("Usuario.Email.FormatoInvalido", "O e-mail não está num formato válido."));

    // Mudanças de situação (RN-ID-16).

    [Fact]
    [Trait("CA", "CA-ID-97")]
    public void Usuario_ativo_e_bloqueado()
    {
        Usuario usuario = CadastrarValido();

        Assert.True(usuario.Bloquear().IsSuccess);
        Assert.Equal(SituacaoUsuario.Bloqueado, usuario.Situacao);
    }

    [Fact]
    [Trait("CA", "CA-ID-98")]
    public void Usuario_bloqueado_e_desbloqueado()
    {
        Usuario usuario = CadastrarBloqueado();

        Assert.True(usuario.Desbloquear().IsSuccess);
        Assert.Equal(SituacaoUsuario.Ativo, usuario.Situacao);
    }

    [Fact]
    [Trait("CA", "CA-ID-99")]
    public void Usuario_bloqueado_nao_e_bloqueado_de_novo()
    {
        Usuario usuario = CadastrarBloqueado();

        AssertRecusadoSemEfeito(usuario, usuario.Bloquear(), SituacaoUsuario.Bloqueado,
            new Error("Usuario.Situacao.JaBloqueado", "O usuário já está bloqueado."));
    }

    [Fact]
    [Trait("CA", "CA-ID-100")]
    public void Usuario_ativo_nao_e_desbloqueado()
    {
        Usuario usuario = CadastrarValido();

        AssertRecusadoSemEfeito(usuario, usuario.Desbloquear(), SituacaoUsuario.Ativo,
            new Error("Usuario.Situacao.JaAtivo", "O usuário já está ativo."));
    }

    // Redefinição de senha (RN-ID-17): a nova senha chega como hash de uma Senha válida (D4).

    [Fact]
    public void Redefinicao_troca_o_hash_da_senha()
    {
        Usuario usuario = CadastrarValido();

        usuario.RedefinirSenha("novo-hash");

        Assert.Equal("novo-hash", usuario.HashDaSenha);
    }

    [Fact]
    [Trait("CA", "CA-ID-106")]
    public void Redefinicao_mantem_o_usuario_bloqueado()
    {
        Usuario usuario = CadastrarBloqueado();

        usuario.RedefinirSenha("novo-hash");

        Assert.Equal("novo-hash", usuario.HashDaSenha);
        Assert.Equal(SituacaoUsuario.Bloqueado, usuario.Situacao);
    }

    [Fact]
    public void Redefinicao_com_hash_vazio_e_erro_de_programacao() =>
        Assert.Throws<ArgumentException>(() => CadastrarValido().RedefinirSenha(""));

    internal static Usuario CadastrarValido() => Cadastrar().Value;

    private static Result<Usuario> Cadastrar(Empresa? empresa = null, string? nome = NomeValido, string? email = EmailValido) =>
        Usuario.Cadastrar(empresa ?? EmpresaTests.CadastrarValida(), nome, email, HashDaSenha);

    private static Usuario CadastrarBloqueado()
    {
        Usuario usuario = CadastrarValido();
        Assert.True(usuario.Bloquear().IsSuccess);
        return usuario;
    }

    private static void AssertRecusado(Result<Usuario> resultado, params Error[] erros)
    {
        Assert.True(resultado.IsFailure);
        Assert.Equal(erros, resultado.Errors);
    }

    // Recusa sem efeito (D9 da atividade 5.4): a situação continua a de antes da operação.
    private static void AssertRecusadoSemEfeito(Usuario usuario, Result resultado, SituacaoUsuario situacaoAnterior, Error erro)
    {
        Assert.True(resultado.IsFailure);
        Assert.Equal([erro], resultado.Errors);
        Assert.Equal(situacaoAnterior, usuario.Situacao);
    }
}
