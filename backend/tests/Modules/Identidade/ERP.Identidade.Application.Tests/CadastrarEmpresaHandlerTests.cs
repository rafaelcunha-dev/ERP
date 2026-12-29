using ERP.Identidade.Application.Empresas;
using ERP.Identidade.Application.Tests.Dubles;
using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Tests;

/// <summary>Cadastro de empresa (RF-ID-04; D5 da atividade 5.8) com dublês, sem banco: unicidade do CNPJ, gravação e Id devolvido; a forma é do domínio, testada na 5.4 (D2).</summary>
public class CadastrarEmpresaHandlerTests
{
    private const string CnpjGravado = "12345678000195";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly BancoEmMemoria _banco = new();

    [Fact]
    [Trait("CA", "CA-ID-81")]
    public async Task O_cadastro_aceito_grava_a_empresa_ativa_uma_vez_e_devolve_o_id()
    {
        Result<Guid> resultado = await CadastrarAsync("12.345.678/0001-95");

        Assert.True(resultado.IsSuccess);
        Empresa empresa = Assert.Single(_banco.Empresas);
        Assert.Equal(empresa.Id, resultado.Value);
        Assert.Equal(CnpjGravado, empresa.Cnpj.Numero);
        Assert.Equal(SituacaoEmpresa.Ativa, empresa.Situacao);
        Assert.Equal(1, _banco.Gravacoes);
    }

    [Theory]
    [Trait("CA", "CA-ID-09")]
    [Trait("CA", "CA-ID-82")]
    [InlineData("12.345.678/0001-95")]
    [InlineData(CnpjGravado)]
    public async Task O_CNPJ_ja_cadastrado_e_recusado_sem_gravar(string cnpj)
    {
        GravarEmpresaExistente();

        AssertRecusado(await CadastrarAsync(cnpj), "O CNPJ já está cadastrado.");
    }

    [Fact]
    [Trait("CA", "CA-ID-10")]
    public async Task O_CNPJ_de_uma_empresa_cancelada_tambem_e_recusado()
    {
        Assert.True(GravarEmpresaExistente().Cancelar().IsSuccess);

        AssertRecusado(await CadastrarAsync(CnpjGravado), "O CNPJ já está cadastrado.");
    }

    [Fact]
    [Trait("CA", "CA-ID-11")]
    public async Task O_CNPJ_mal_formado_e_recusado_pela_forma_sem_consultar_a_unicidade()
    {
        GravarEmpresaExistente();

        AssertRecusado(await CadastrarAsync("12..345.678/0001-95"), "O CNPJ tem no máximo 18 caracteres.");
        Assert.Empty(_banco.CnpjsProcurados);
    }

    private Empresa GravarEmpresaExistente()
    {
        Empresa empresa = Empresa.Cadastrar(CnpjGravado, "Empresa A Ltda").Value;
        _banco.Empresas.Add(empresa);
        return empresa;
    }

    private Task<Result<Guid>> CadastrarAsync(string cnpj) =>
        new CadastrarEmpresaHandler(_banco, _banco)
            .ExecutarAsync(new CadastrarEmpresaCommand(cnpj, "Empresa B Ltda"), Cancelamento);

    // Nada gravado: só a empresa que já existia, e nenhuma gravação.
    private void AssertRecusado(Result<Guid> resultado, string mensagem)
    {
        Assert.Equal(mensagem, Assert.Single(resultado.Errors).Message);
        Assert.Single(_banco.Empresas);
        Assert.Equal(0, _banco.Gravacoes);
    }
}
