using ERP.Identidade.Application.Tests.Dubles;
using ERP.Identidade.Application.Usuarios;
using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Tests;

/// <summary>Cadastro de usuário (RF-ID-04 e RN-ID-06 · INV-ID-01; D7 da atividade 5.8) com dublês, sem banco: etapas empresa, senha, dados e unicidade do e-mail; a forma dos dados é do domínio, testada na 5.4 (D2).</summary>
public class CadastrarUsuarioHandlerTests
{
    private const string CnpjDaEmpresaA = "12345678000195";
    private const string Email = "ana@empresa.com";
    private const string Senha = "cavalo bateria grampo";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly BancoEmMemoria _banco = new();
    private readonly HashDeSenhaDeTeste _hash = new();

    [Fact]
    [Trait("CA", "CA-ID-83")]
    public async Task O_cadastro_aceito_grava_o_usuario_ativo_na_empresa_com_o_hash_da_senha()
    {
        Empresa empresa = GravarEmpresa(CnpjDaEmpresaA, SituacaoEmpresa.Ativa);

        Result<Guid> resultado = await CadastrarAsync("12.345.678/0001-95", Email, Senha);

        Assert.True(resultado.IsSuccess);
        Usuario usuario = Assert.Single(_banco.Usuarios);
        Assert.Equal(usuario.Id, resultado.Value);
        Assert.Equal(empresa.Id, usuario.EmpresaId);
        Assert.Equal(SituacaoUsuario.Ativo, usuario.Situacao);
        Assert.Equal(HashDeSenhaDeTeste.HashDe(Senha), usuario.HashDaSenha);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Fact]
    [Trait("CA", "CA-ID-95")]
    public async Task O_usuario_e_gravado_na_empresa_suspensa()
    {
        GravarEmpresa(CnpjDaEmpresaA, SituacaoEmpresa.Suspensa);

        Assert.True((await CadastrarAsync(CnpjDaEmpresaA, Email, Senha)).IsSuccess);
        Assert.Single(_banco.Usuarios);
    }

    [Theory]
    [Trait("CA", "CA-ID-34")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Sem_o_CNPJ_o_cadastro_e_recusado_com_empresa_obrigatoria(string? cnpj)
    {
        GravarEmpresa(CnpjDaEmpresaA, SituacaoEmpresa.Ativa);

        AssertRecusado(await CadastrarAsync(cnpj, Email, Senha), "A empresa é obrigatória.");
        Assert.Empty(_banco.CnpjsProcurados);
    }

    [Fact]
    [Trait("CA", "CA-ID-35")]
    [Trait("CA", "CA-ID-84")]
    public async Task O_CNPJ_sem_empresa_e_recusado_com_empresa_nao_encontrada()
    {
        GravarEmpresa(CnpjDaEmpresaA, SituacaoEmpresa.Ativa);

        AssertRecusado(await CadastrarAsync("11222333000181", Email, Senha), "A empresa não foi encontrada.");
    }

    [Fact]
    [Trait("CA", "CA-ID-96")]
    public async Task A_empresa_cancelada_nao_recebe_usuario_e_nada_e_gravado()
    {
        GravarEmpresa(CnpjDaEmpresaA, SituacaoEmpresa.Cancelada);

        AssertRecusado(await CadastrarAsync(CnpjDaEmpresaA, Email, Senha), "A empresa está cancelada e não recebe usuários novos.");
    }

    [Fact]
    [Trait("CA", "CA-ID-31")]
    public async Task O_e_mail_repetido_na_mesma_empresa_e_recusado()
    {
        Empresa empresa = GravarEmpresa(CnpjDaEmpresaA, SituacaoEmpresa.Ativa);
        GravarUsuario(empresa, Email);

        AssertRecusado(await CadastrarAsync(CnpjDaEmpresaA, Email, Senha), "O e-mail já está cadastrado.", usuariosExistentes: 1);
    }

    [Fact]
    [Trait("CA", "CA-ID-32")]
    public async Task O_e_mail_com_outra_caixa_em_outra_empresa_e_recusado()
    {
        GravarUsuario(GravarEmpresa(CnpjDaEmpresaA, SituacaoEmpresa.Ativa), Email);
        GravarEmpresa("98765432000110", SituacaoEmpresa.Ativa);

        AssertRecusado(
            await CadastrarAsync("98765432000110", "Ana@Empresa.com", Senha), "O e-mail já está cadastrado.", usuariosExistentes: 1);
    }

    [Fact]
    [Trait("CA", "CA-ID-33")]
    public async Task O_e_mail_de_um_usuario_bloqueado_tambem_e_recusado()
    {
        Empresa empresa = GravarEmpresa(CnpjDaEmpresaA, SituacaoEmpresa.Ativa);
        Assert.True(GravarUsuario(empresa, Email).Bloquear().IsSuccess);

        AssertRecusado(await CadastrarAsync(CnpjDaEmpresaA, Email, Senha), "O e-mail já está cadastrado.", usuariosExistentes: 1);
    }

    // RF-ID-04, mensagens das regras de cada dado: teste técnico, sem Trait.
    [Fact]
    public async Task O_CNPJ_mal_formado_e_recusado_pela_forma()
    {
        GravarEmpresa(CnpjDaEmpresaA, SituacaoEmpresa.Ativa);

        AssertRecusado(await CadastrarAsync("12.345.678/0001-9", Email, Senha), "O CNPJ deve ter 14 dígitos.");
        Assert.Empty(_banco.CnpjsProcurados);
    }

    // D7: a senha fora da RN-ID-07 recusa antes dos dados do usuário; teste técnico, sem Trait.
    [Fact]
    public async Task A_senha_fora_das_regras_e_recusada_sem_gravar()
    {
        GravarEmpresa(CnpjDaEmpresaA, SituacaoEmpresa.Ativa);

        AssertRecusado(await CadastrarAsync(CnpjDaEmpresaA, Email, "senha14caracts"), "A senha tem no mínimo 15 caracteres.");
        Assert.Empty(_banco.EmailsProcurados);
    }

    private Empresa GravarEmpresa(string cnpj, SituacaoEmpresa situacao)
    {
        Empresa empresa = Empresa.Cadastrar(cnpj, "Empresa de Teste").Value;
        Result mudanca = situacao switch
        {
            SituacaoEmpresa.Suspensa => empresa.Suspender(),
            SituacaoEmpresa.Cancelada => empresa.Cancelar(),
            _ => Result.Success(),
        };
        Assert.True(mudanca.IsSuccess);
        _banco.Empresas.Add(empresa);
        return empresa;
    }

    private Usuario GravarUsuario(Empresa empresa, string email)
    {
        Usuario usuario = Usuario.Cadastrar(empresa, "Ana Souza", email, HashDeSenhaDeTeste.HashDe(Senha)).Value;
        _banco.Usuarios.Add(usuario);
        return usuario;
    }

    private Task<Result<Guid>> CadastrarAsync(string? cnpj, string email, string senha) =>
        new CadastrarUsuarioHandler(_banco, _banco, _banco, _hash)
            .ExecutarAsync(new CadastrarUsuarioCommand(cnpj, "Maria Silva", email, senha), Cancelamento);

    // Nada gravado: só os usuários que o teste colocou, e nenhuma gravação.
    private void AssertRecusado(Result<Guid> resultado, string mensagem, int usuariosExistentes = 0)
    {
        Assert.Equal(mensagem, Assert.Single(resultado.Errors).Message);
        Assert.Equal(usuariosExistentes, _banco.Usuarios.Count);
        Assert.Equal(0, _banco.Gravacoes);
    }
}
