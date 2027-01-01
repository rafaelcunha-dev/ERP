using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaVendedorCicloDeVidaTests
{
    // Alteração, retirada e reinclusão do papel Vendedor (RN-18 e RN-29); a situação do vendedor é independente da situação da pessoa (RN-25).

    private static readonly DateOnly _hoje = DadosPessoaValidos.Hoje;

    [Fact]
    [Trait("CA", "CA-328")]
    public void Vendedor_ativo_alterado_para_inativo_sem_data_fica_inativo_sem_data()
    {
        Pessoa pessoa = ComVendedor(new DadosVendedor());

        Assert.True(pessoa.AlterarVendedor(new DadosVendedor { Ativo = false }, _hoje, codigoEmUso: false).IsSuccess);

        Assert.False(pessoa.Vendedor!.Ativo);
        Assert.Null(pessoa.Vendedor.DataInativacao);
    }

    [Fact]
    [Trait("CA", "CA-329")]
    public void Vendedor_inativo_alterado_para_ativo_mantem_a_data_de_inativacao()
    {
        var data = new DateOnly(2026, 3, 10);
        Pessoa pessoa = ComVendedor(new DadosVendedor { Ativo = false, DataInativacao = data });

        Assert.True(pessoa.AlterarVendedor(new DadosVendedor { Ativo = true, DataInativacao = data }, _hoje, codigoEmUso: false).IsSuccess);

        Assert.True(pessoa.Vendedor!.Ativo);
        Assert.Equal(data, pessoa.Vendedor.DataInativacao);
    }

    [Theory]
    [Trait("CA", "CA-330")]
    [InlineData(2026, 1, 10)]
    [InlineData(2027, 6, 30)]
    public void Vendedor_ativo_com_data_de_inativacao_na_faixa_continua_ativo(int ano, int mes, int dia)
    {
        Pessoa pessoa = ComVendedor(new DadosVendedor());

        Assert.True(pessoa.AlterarVendedor(new DadosVendedor { DataInativacao = new DateOnly(ano, mes, dia) }, _hoje, codigoEmUso: false).IsSuccess);

        Assert.True(pessoa.Vendedor!.Ativo);
    }

    [Fact]
    [Trait("CA", "CA-331")]
    public void Inativacao_do_vendedor_mantem_o_papel_o_codigo_e_a_comissao()
    {
        var dados = new DadosVendedor { Codigo = "V01", ComissaoPadrao = 5.00m };
        Pessoa pessoa = ComVendedor(dados);
        Vendedor vendedor = pessoa.Vendedor!;

        Assert.True(pessoa.AlterarVendedor(dados with { Ativo = false }, _hoje, codigoEmUso: false).IsSuccess);

        Assert.Same(vendedor, pessoa.Vendedor);
        Assert.False(vendedor.Retirado);
        Assert.False(vendedor.Ativo);
        Assert.Equal("V01", vendedor.Codigo);
        Assert.Equal(5.00m, vendedor.ComissaoPadrao);
    }

    [Fact]
    [Trait("CA", "CA-129")]
    public void Alteracao_do_vendedor_mantendo_o_codigo_e_aceita()
    {
        Pessoa pessoa = ComVendedor(new DadosVendedor { Codigo = "V01" });

        Assert.True(pessoa.AlterarVendedor(new DadosVendedor { Codigo = "V01", MetaMensal = 1000.00m }, _hoje, codigoEmUso: false).IsSuccess);

        Assert.Equal("V01", pessoa.Vendedor!.Codigo);
        Assert.Equal(1000.00m, pessoa.Vendedor.MetaMensal);
    }

    [Fact]
    [Trait("CA", "CA-319")]
    public void Reinclusao_do_vendedor_sem_alterar_o_codigo_o_recupera()
    {
        Pessoa pessoa = VendedorRetirado();

        Assert.True(pessoa.IncluirVendedor(new DadosVendedor { Codigo = "V01" }, _hoje, codigoEmUso: false).IsSuccess);

        Assert.False(pessoa.Vendedor!.Retirado);
        Assert.Equal("V01", pessoa.Vendedor.Codigo);
    }

    [Fact]
    [Trait("CA", "CA-321")]
    public void Reinclusao_do_vendedor_com_outro_codigo_aplica_o_novo_codigo()
    {
        Pessoa pessoa = VendedorRetirado();

        Assert.True(pessoa.IncluirVendedor(new DadosVendedor { Codigo = "V02" }, _hoje, codigoEmUso: false).IsSuccess);

        Assert.False(pessoa.Vendedor!.Retirado);
        Assert.Equal("V02", pessoa.Vendedor.Codigo);
    }

    [Fact]
    [Trait("CA", "CA-322")]
    public void Reinclusao_do_vendedor_sem_codigo_o_deixa_sem_codigo()
    {
        Pessoa pessoa = VendedorRetirado();

        Assert.True(pessoa.IncluirVendedor(new DadosVendedor(), _hoje, codigoEmUso: false).IsSuccess);

        Assert.False(pessoa.Vendedor!.Retirado);
        Assert.Null(pessoa.Vendedor.Codigo);
    }

    [Fact]
    [Trait("CA", "CA-334")]
    public void Ativacao_do_vendedor_nao_altera_a_pessoa_bloqueada()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            Situacao = SituacaoPessoa.Bloqueada,
            Vendedor = new DadosVendedor { Ativo = false },
        });

        Assert.True(pessoa.AlterarVendedor(new DadosVendedor { Ativo = true }, _hoje, codigoEmUso: false).IsSuccess);

        Assert.True(pessoa.Vendedor!.Ativo);
        Assert.Equal(SituacaoPessoa.Bloqueada, pessoa.Situacao);
    }

    [Fact]
    [Trait("CA", "CA-335")]
    public void Inativacao_do_vendedor_nao_altera_a_pessoa_ativa()
    {
        Pessoa pessoa = ComVendedor(new DadosVendedor());

        Assert.True(pessoa.AlterarVendedor(new DadosVendedor { Ativo = false }, _hoje, codigoEmUso: false).IsSuccess);

        Assert.False(pessoa.Vendedor!.Ativo);
        Assert.Equal(SituacaoPessoa.Ativa, pessoa.Situacao);
    }

    [Theory]
    [Trait("CA", "CA-350")]
    [Trait("CA", "CA-351")]
    [InlineData(true)]
    [InlineData(false)]
    public void Retirada_do_vendedor_com_clientes_vinculados_e_recusada(bool vendedorAtivo)
    {
        Pessoa pessoa = ComVendedor(new DadosVendedor { Ativo = vendedorAtivo });

        AssertRecusado(
            pessoa.RetirarVendedor(possuiOutrosClientesVinculados: true),
            "Vendedor.ClientesVinculados",
            "O vendedor possui clientes vinculados; substitua ou remova o vendedor responsável desses clientes antes.",
            campo: null);
        Assert.False(pessoa.Vendedor!.Retirado);
    }

    [Fact]
    [Trait("CA", "CA-352")]
    [Trait("CA", "CA-360")]
    public void Retirada_do_vendedor_sem_clientes_vinculados_em_atividade_e_aceita()
    {
        Pessoa pessoa = ComVendedor(new DadosVendedor());

        Assert.True(pessoa.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess);

        Assert.True(pessoa.Vendedor!.Retirado);
    }

    [Fact]
    [Trait("CA", "CA-325")]
    public void Restauracao_mantem_o_vendedor_retirado_com_o_codigo_guardado()
    {
        Pessoa pessoa = VendedorRetirado();
        Excluir(pessoa);

        Assert.True(pessoa.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: true).IsSuccess);

        Assert.False(pessoa.Excluida);
        Assert.True(pessoa.Vendedor!.Retirado);
        Assert.Equal("V01", pessoa.Vendedor.Codigo);
    }

    // Regras comuns aos papéis aplicadas ao Vendedor (sem CA).

    [Fact]
    public void Inclusao_do_vendedor_ja_exercido_e_recusada() =>
        AssertRecusado(
            ComVendedor(new DadosVendedor()).IncluirVendedor(new DadosVendedor(), _hoje, codigoEmUso: false),
            "Vendedor.JaExercido", "A pessoa já é vendedora.", campo: null);

    [Theory]
    [InlineData("AlterarVendedor")]
    [InlineData("RetirarVendedor")]
    public void Alteracao_ou_retirada_do_vendedor_nao_exercido_e_recusada(string operacao) =>
        AssertRecusado(
            Operar(Cadastrar(DadosPessoaValidos.Criar()), operacao),
            "Vendedor.NaoExercido", "A pessoa não é vendedora.", campo: null);

    [Theory]
    [InlineData("IncluirVendedor")]
    [InlineData("AlterarVendedor")]
    [InlineData("RetirarVendedor")]
    public void Operacao_do_vendedor_em_pessoa_excluida_e_recusada(string operacao)
    {
        Pessoa pessoa = ComVendedor(new DadosVendedor());
        Excluir(pessoa);

        AssertRecusado(
            Operar(pessoa, operacao), "Pessoa.Excluida", "A pessoa está excluída e precisa ser restaurada antes.", campo: null);
        Assert.False(pessoa.Vendedor!.Retirado);
        Assert.True(pessoa.Vendedor.Ativo);
    }

    private static Pessoa ComVendedor(DadosVendedor dados) =>
        Cadastrar(DadosPessoaValidos.Criar() with { Vendedor = dados });

    private static Pessoa VendedorRetirado()
    {
        Pessoa pessoa = ComVendedor(new DadosVendedor { Codigo = "V01" });
        Assert.True(pessoa.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess);
        return pessoa;
    }

    private static Result Operar(Pessoa pessoa, string operacao) => operacao switch
    {
        "IncluirVendedor" => pessoa.IncluirVendedor(new DadosVendedor(), _hoje, codigoEmUso: false),
        "AlterarVendedor" => pessoa.AlterarVendedor(new DadosVendedor { Ativo = false }, _hoje, codigoEmUso: false),
        "RetirarVendedor" => pessoa.RetirarVendedor(possuiOutrosClientesVinculados: false),
        _ => throw new ArgumentOutOfRangeException(nameof(operacao)),
    };
}
