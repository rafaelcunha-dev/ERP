using ERP.SharedKernel;

namespace ERP.Identidade.Domain.Tests;

public class EmpresaTests
{
    private const string CnpjValido = "12.345.678/0001-95";
    private const string RazaoSocialValida = "Padaria Pão Quente";

    // Cadastro: CNPJ (RN-ID-01), razão social (RN-ID-02) e situação inicial (RN-ID-03).

    [Fact]
    [Trait("CA", "CA-ID-01")]
    public void Empresa_e_cadastrada_com_o_cnpj_sem_a_mascara() =>
        Assert.Equal("12345678000195", CadastrarValida().Cnpj.Numero);

    [Fact]
    [Trait("CA", "CA-ID-18")]
    public void Empresa_nasce_ativa_e_com_id()
    {
        Empresa empresa = CadastrarValida();

        Assert.Equal(SituacaoEmpresa.Ativa, empresa.Situacao);
        Assert.NotEqual(Guid.Empty, empresa.Id);
    }

    [Theory]
    [Trait("CA", "CA-ID-12")]
    [Trait("CA", "CA-ID-15")]
    [InlineData(3)]
    [InlineData(150)]
    public void Razao_social_no_limite_do_tamanho_e_aceita(int tamanho)
    {
        string razaoSocial = new('A', tamanho);

        Assert.Equal(razaoSocial, Empresa.Cadastrar(CnpjValido, razaoSocial).Value.RazaoSocial);
    }

    [Fact]
    [Trait("CA", "CA-ID-17")]
    public void Razao_social_e_guardada_normalizada() =>
        Assert.Equal("Padaria Pão Quente", Empresa.Cadastrar(CnpjValido, "  Padaria   Pão Quente  ").Value.RazaoSocial);

    [Theory]
    [Trait("CA", "CA-ID-13")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Razao_social_nao_informada_e_recusada(string? razaoSocial) =>
        AssertRecusado(Empresa.Cadastrar(CnpjValido, razaoSocial),
            new Error("Empresa.RazaoSocial.Obrigatoria", "A razão social é obrigatória."));

    [Fact]
    [Trait("CA", "CA-ID-14")]
    public void Razao_social_com_2_caracteres_e_recusada() =>
        AssertRecusado(Empresa.Cadastrar(CnpjValido, "AB"),
            new Error("Empresa.RazaoSocial.TamanhoMinimo", "A razão social tem no mínimo 3 caracteres."));

    [Fact]
    [Trait("CA", "CA-ID-16")]
    public void Razao_social_com_151_caracteres_e_recusada() =>
        AssertRecusado(Empresa.Cadastrar(CnpjValido, new string('A', 151)),
            new Error("Empresa.RazaoSocial.TamanhoMaximo", "A razão social tem no máximo 150 caracteres."));

    [Fact]
    public void Cadastro_com_cnpj_e_razao_social_invalidos_devolve_um_erro_de_cada() =>
        AssertRecusado(Empresa.Cadastrar("12.ABC", null),
            new Error("Cnpj.SomenteNumeros", "O CNPJ deve conter somente números."),
            new Error("Empresa.RazaoSocial.Obrigatoria", "A razão social é obrigatória."));

    // Mudanças de situação (RN-ID-15).

    [Fact]
    [Trait("CA", "CA-ID-89")]
    public void Empresa_ativa_e_suspensa()
    {
        Empresa empresa = CadastrarValida();

        Assert.True(empresa.Suspender().IsSuccess);
        Assert.Equal(SituacaoEmpresa.Suspensa, empresa.Situacao);
    }

    [Fact]
    [Trait("CA", "CA-ID-90")]
    public void Empresa_suspensa_e_reativada()
    {
        Empresa empresa = CadastrarNaSituacao(SituacaoEmpresa.Suspensa);

        Assert.True(empresa.Reativar().IsSuccess);
        Assert.Equal(SituacaoEmpresa.Ativa, empresa.Situacao);
    }

    [Theory]
    [Trait("CA", "CA-ID-91")]
    [InlineData(SituacaoEmpresa.Ativa)]
    [InlineData(SituacaoEmpresa.Suspensa)]
    public void Empresa_ativa_ou_suspensa_e_cancelada(SituacaoEmpresa situacao)
    {
        Empresa empresa = CadastrarNaSituacao(situacao);

        Assert.True(empresa.Cancelar().IsSuccess);
        Assert.Equal(SituacaoEmpresa.Cancelada, empresa.Situacao);
    }

    [Theory]
    [Trait("CA", "CA-ID-92")]
    [InlineData(nameof(Empresa.Suspender))]
    [InlineData(nameof(Empresa.Reativar))]
    [InlineData(nameof(Empresa.Cancelar))]
    public void Empresa_cancelada_nao_muda_mais_de_situacao(string operacao)
    {
        Empresa empresa = CadastrarNaSituacao(SituacaoEmpresa.Cancelada);

        AssertRecusadoSemEfeito(empresa, Executar(empresa, operacao), SituacaoEmpresa.Cancelada,
            new Error("Empresa.Situacao.Cancelada", "A empresa está cancelada e não muda mais de situação."));
    }

    [Fact]
    [Trait("CA", "CA-ID-93")]
    public void Empresa_suspensa_nao_e_suspensa_de_novo()
    {
        Empresa empresa = CadastrarNaSituacao(SituacaoEmpresa.Suspensa);

        AssertRecusadoSemEfeito(empresa, empresa.Suspender(), SituacaoEmpresa.Suspensa,
            new Error("Empresa.Situacao.JaSuspensa", "A empresa já está suspensa."));
    }

    [Fact]
    [Trait("CA", "CA-ID-94")]
    public void Empresa_ativa_nao_e_reativada()
    {
        Empresa empresa = CadastrarValida();

        AssertRecusadoSemEfeito(empresa, empresa.Reativar(), SituacaoEmpresa.Ativa,
            new Error("Empresa.Situacao.JaAtiva", "A empresa já está ativa."));
    }

    internal static Empresa CadastrarValida() => Empresa.Cadastrar(CnpjValido, RazaoSocialValida).Value;

    internal static Empresa CadastrarNaSituacao(SituacaoEmpresa situacao)
    {
        Empresa empresa = CadastrarValida();
        Result resultado = situacao switch
        {
            SituacaoEmpresa.Ativa => Result.Success(),
            SituacaoEmpresa.Suspensa => empresa.Suspender(),
            SituacaoEmpresa.Cancelada => empresa.Cancelar(),
            _ => throw new ArgumentOutOfRangeException(nameof(situacao)),
        };
        Assert.True(resultado.IsSuccess);
        return empresa;
    }

    private static Result Executar(Empresa empresa, string operacao) => operacao switch
    {
        nameof(Empresa.Suspender) => empresa.Suspender(),
        nameof(Empresa.Reativar) => empresa.Reativar(),
        nameof(Empresa.Cancelar) => empresa.Cancelar(),
        _ => throw new ArgumentOutOfRangeException(nameof(operacao)),
    };

    private static void AssertRecusado(Result<Empresa> resultado, params Error[] erros)
    {
        Assert.True(resultado.IsFailure);
        Assert.Equal(erros, resultado.Errors);
    }

    // Recusa sem efeito (D9 da atividade 5.4): a situação continua a de antes da operação.
    private static void AssertRecusadoSemEfeito(Empresa empresa, Result resultado, SituacaoEmpresa situacaoAnterior, Error erro)
    {
        Assert.True(resultado.IsFailure);
        Assert.Equal([erro], resultado.Errors);
        Assert.Equal(situacaoAnterior, empresa.Situacao);
    }
}
