using ERP.Identidade.Application.Empresas;
using ERP.Identidade.Application.Tests.Dubles;
using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application.Tests;

/// <summary>Mudança de situação da empresa (RN-ID-15; D5 da atividade 5.8) com dublês, sem banco: empresa achada pelo CNPJ, uma gravação quando aceita e nenhuma quando recusada; as regras de situação são do domínio, testadas na 5.4 (D2).</summary>
public class SituacaoDaEmpresaTests
{
    private const string CnpjGravado = "12345678000195";
    private const string CnpjComMascara = "12.345.678/0001-95";
    private const string Suspender = "suspender";
    private const string Reativar = "reativar";
    private const string Cancelar = "cancelar";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private readonly BancoEmMemoria _banco = new();

    [Fact]
    [Trait("CA", "CA-ID-89")]
    public async Task A_suspensao_da_empresa_ativa_grava_a_empresa_suspensa()
    {
        Empresa empresa = GravarEmpresa(SituacaoEmpresa.Ativa);

        AssertAceito(await ExecutarAsync(Suspender, CnpjComMascara), empresa, SituacaoEmpresa.Suspensa);
    }

    [Fact]
    [Trait("CA", "CA-ID-90")]
    public async Task A_reativacao_da_empresa_suspensa_grava_a_empresa_ativa()
    {
        Empresa empresa = GravarEmpresa(SituacaoEmpresa.Suspensa);

        AssertAceito(await ExecutarAsync(Reativar, CnpjComMascara), empresa, SituacaoEmpresa.Ativa);
    }

    [Theory]
    [Trait("CA", "CA-ID-91")]
    [InlineData(SituacaoEmpresa.Ativa)]
    [InlineData(SituacaoEmpresa.Suspensa)]
    public async Task O_cancelamento_da_empresa_ativa_ou_suspensa_grava_a_empresa_cancelada(SituacaoEmpresa situacao)
    {
        Empresa empresa = GravarEmpresa(situacao);

        AssertAceito(await ExecutarAsync(Cancelar, CnpjComMascara), empresa, SituacaoEmpresa.Cancelada);
    }

    [Theory]
    [Trait("CA", "CA-ID-92")]
    [InlineData(Suspender)]
    [InlineData(Reativar)]
    [InlineData(Cancelar)]
    public async Task A_empresa_cancelada_nao_muda_de_situacao_e_nada_e_gravado(string operacao)
    {
        Empresa empresa = GravarEmpresa(SituacaoEmpresa.Cancelada);

        AssertRecusado(await ExecutarAsync(operacao, CnpjGravado), "A empresa está cancelada e não muda mais de situação.");
        Assert.Equal(SituacaoEmpresa.Cancelada, empresa.Situacao);
    }

    [Fact]
    [Trait("CA", "CA-ID-93")]
    public async Task A_suspensao_da_empresa_ja_suspensa_e_recusada_sem_gravar()
    {
        GravarEmpresa(SituacaoEmpresa.Suspensa);

        AssertRecusado(await ExecutarAsync(Suspender, CnpjGravado), "A empresa já está suspensa.");
    }

    [Fact]
    [Trait("CA", "CA-ID-94")]
    public async Task A_reativacao_da_empresa_ja_ativa_e_recusada_sem_gravar()
    {
        GravarEmpresa(SituacaoEmpresa.Ativa);

        AssertRecusado(await ExecutarAsync(Reativar, CnpjGravado), "A empresa já está ativa.");
    }

    // RF-ID-04, sem critério próprio de empresa: teste técnico, sem Trait.
    [Theory]
    [InlineData(Suspender)]
    [InlineData(Reativar)]
    [InlineData(Cancelar)]
    public async Task O_CNPJ_nao_cadastrado_e_recusado_com_empresa_nao_encontrada(string operacao)
    {
        GravarEmpresa(SituacaoEmpresa.Ativa);

        AssertRecusado(await ExecutarAsync(operacao, "11222333000181"), "A empresa não foi encontrada.");
    }

    // RF-ID-04, mensagens das regras de cada dado: teste técnico, sem Trait.
    [Theory]
    [InlineData(Suspender)]
    [InlineData(Reativar)]
    [InlineData(Cancelar)]
    public async Task O_CNPJ_mal_formado_e_recusado_pela_forma_sem_consultar_a_empresa(string operacao)
    {
        GravarEmpresa(SituacaoEmpresa.Ativa);

        AssertRecusado(await ExecutarAsync(operacao, "12.345.678/0001-9"), "O CNPJ deve ter 14 dígitos.");
        Assert.Empty(_banco.CnpjsProcurados);
    }

    private Empresa GravarEmpresa(SituacaoEmpresa situacao)
    {
        Empresa empresa = Empresa.Cadastrar(CnpjGravado, "Empresa A Ltda").Value;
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

    private Task<Result> ExecutarAsync(string operacao, string cnpj) => operacao switch
    {
        Suspender => new SuspenderEmpresaHandler(_banco, _banco).ExecutarAsync(new SuspenderEmpresaCommand(cnpj), Cancelamento),
        Reativar => new ReativarEmpresaHandler(_banco, _banco).ExecutarAsync(new ReativarEmpresaCommand(cnpj), Cancelamento),
        Cancelar => new CancelarEmpresaHandler(_banco, _banco).ExecutarAsync(new CancelarEmpresaCommand(cnpj), Cancelamento),
        _ => throw new ArgumentOutOfRangeException(nameof(operacao), operacao, "Operação desconhecida."),
    };

    private void AssertAceito(Result resultado, Empresa empresa, SituacaoEmpresa situacao)
    {
        Assert.True(resultado.IsSuccess);
        Assert.Equal(situacao, empresa.Situacao);
        Assert.Equal(1, _banco.Gravacoes);
    }

    private void AssertRecusado(Result resultado, string mensagem)
    {
        Assert.Equal(mensagem, Assert.Single(resultado.Errors).Message);
        Assert.Equal(0, _banco.Gravacoes);
    }
}
