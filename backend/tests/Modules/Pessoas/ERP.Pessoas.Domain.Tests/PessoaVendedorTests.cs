using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaVendedorTests
{
    private static DadosCadastroPessoa ComVendedor(DadosVendedor vendedor) =>
        DadosPessoaValidos.Criar() with { Vendedor = vendedor };

    // Padrões e independência do Colaborador (RN-18).

    [Fact]
    [Trait("CA", "CA-110")]
    public void Vendedor_sem_dados_fica_ativo_com_os_padroes()
    {
        Vendedor? vendedor = Cadastrar(ComVendedor(new DadosVendedor())).Vendedor;

        Assert.NotNull(vendedor);
        Assert.True(vendedor.Ativo);
        Assert.Equal(0m, vendedor.ComissaoPadrao);
        Assert.Equal(0m, vendedor.MetaMensal);
        Assert.Null(vendedor.Codigo);
        Assert.Null(vendedor.NomeExibicao);
        Assert.Null(vendedor.DataAdmissao);
        Assert.Null(vendedor.DataInativacao);
    }

    [Fact]
    [Trait("CA", "CA-111")]
    public void Pessoa_com_o_papel_vendedor_e_sem_o_papel_colaborador_e_aceita()
    {
        Pessoa pessoa = Cadastrar(ComVendedor(new DadosVendedor()));

        Assert.NotNull(pessoa.Vendedor);
        Assert.Null(pessoa.Colaborador);
    }

    // Código (RN-18): só os espaços das pontas são removidos; a unicidade fica na Etapa 06.

    [Fact]
    [Trait("CA", "CA-477")]
    public void Codigo_com_30_caracteres_e_aceito()
    {
        string codigo = new('V', 30);
        Assert.Equal(codigo, Cadastrar(ComVendedor(new DadosVendedor { Codigo = codigo })).Vendedor?.Codigo);
    }

    [Fact]
    [Trait("CA", "CA-114")]
    public void Codigo_com_31_caracteres_e_recusado() =>
        AssertRecusado(
            ComVendedor(new DadosVendedor { Codigo = new string('V', 31) }),
            "Vendedor.Codigo.TamanhoMaximo", "O código de vendedor tem no máximo 30 caracteres.", "Vendedor.Codigo");

    [Fact]
    [Trait("CA", "CA-124")]
    public void Codigo_so_com_espacos_fica_como_nao_informado() =>
        Assert.Null(Cadastrar(ComVendedor(new DadosVendedor { Codigo = "   " })).Vendedor?.Codigo);

    [Fact]
    public void Codigo_e_guardado_como_informado_sem_os_espacos_das_pontas() =>
        Assert.Equal("v01", Cadastrar(ComVendedor(new DadosVendedor { Codigo = " v01 " })).Vendedor?.Codigo);

    // Nome de exibição (RN-18): normalização da RN-02.

    [Fact]
    [Trait("CA", "CA-115")]
    public void Nome_de_exibicao_e_guardado_normalizado() =>
        Assert.Equal(
            "Marcos Vendas",
            Cadastrar(ComVendedor(new DadosVendedor { NomeExibicao = " Marcos  Vendas " })).Vendedor?.NomeExibicao);

    [Fact]
    [Trait("CA", "CA-478")]
    public void Nome_de_exibicao_com_120_caracteres_e_aceito()
    {
        string nome = new('a', 120);
        Assert.Equal(nome, Cadastrar(ComVendedor(new DadosVendedor { NomeExibicao = nome })).Vendedor?.NomeExibicao);
    }

    [Fact]
    [Trait("CA", "CA-116")]
    public void Nome_de_exibicao_com_121_caracteres_e_recusado() =>
        AssertRecusado(
            ComVendedor(new DadosVendedor { NomeExibicao = new string('a', 121) }),
            "Vendedor.NomeExibicao.TamanhoMaximo", "O nome de exibição tem no máximo 120 caracteres.", "Vendedor.NomeExibicao");

    // Comissão padrão (RN-18).

    [Fact]
    [Trait("CA", "CA-117")]
    public void Comissao_zero_ou_cem_e_aceita()
    {
        Assert.Equal(0.00m, Cadastrar(ComVendedor(new DadosVendedor { ComissaoPadrao = 0.00m })).Vendedor?.ComissaoPadrao);
        Assert.Equal(100.00m, Cadastrar(ComVendedor(new DadosVendedor { ComissaoPadrao = 100.00m })).Vendedor?.ComissaoPadrao);
    }

    [Fact]
    [Trait("CA", "CA-118")]
    public void Comissao_abaixo_de_zero_ou_acima_de_cem_e_recusada()
    {
        AssertRecusado(
            ComVendedor(new DadosVendedor { ComissaoPadrao = -0.01m }),
            "Vendedor.ComissaoPadrao.ForaDoIntervalo", "A comissão padrão deve estar entre 0,00 e 100,00.", "Vendedor.ComissaoPadrao");
        AssertRecusado(
            ComVendedor(new DadosVendedor { ComissaoPadrao = 100.01m }),
            "Vendedor.ComissaoPadrao.ForaDoIntervalo", "A comissão padrão deve estar entre 0,00 e 100,00.", "Vendedor.ComissaoPadrao");
    }

    [Fact]
    [Trait("CA", "CA-125")]
    public void Comissao_com_mais_de_2_casas_decimais_e_recusada() =>
        AssertRecusado(
            ComVendedor(new DadosVendedor { ComissaoPadrao = 5.555m }),
            "Vendedor.ComissaoPadrao.CasasDecimais", "A comissão padrão tem no máximo 2 casas decimais.", "Vendedor.ComissaoPadrao");

    // Meta mensal (RN-18).

    [Fact]
    [Trait("CA", "CA-119")]
    public void Meta_mensal_zero_e_aceita() =>
        Assert.Equal(0.00m, Cadastrar(ComVendedor(new DadosVendedor { MetaMensal = 0.00m })).Vendedor?.MetaMensal);

    [Fact]
    [Trait("CA", "CA-120")]
    public void Meta_mensal_negativa_e_recusada() =>
        AssertRecusado(
            ComVendedor(new DadosVendedor { MetaMensal = -0.01m }),
            "Vendedor.MetaMensal.ForaDoIntervalo", "A meta mensal deve estar entre 0,00 e 9.999.999.999.999,99.", "Vendedor.MetaMensal");

    [Fact]
    [Trait("CA", "CA-121")]
    public void Meta_mensal_maxima_e_aceita() =>
        Assert.Equal(
            9_999_999_999_999.99m,
            Cadastrar(ComVendedor(new DadosVendedor { MetaMensal = 9_999_999_999_999.99m })).Vendedor?.MetaMensal);

    [Fact]
    [Trait("CA", "CA-121")]
    public void Meta_mensal_acima_do_maximo_e_recusada() =>
        AssertRecusado(
            ComVendedor(new DadosVendedor { MetaMensal = 10_000_000_000_000.00m }),
            "Vendedor.MetaMensal.ForaDoIntervalo", "A meta mensal deve estar entre 0,00 e 9.999.999.999.999,99.", "Vendedor.MetaMensal");

    [Fact]
    [Trait("CA", "CA-126")]
    public void Meta_mensal_com_mais_de_2_casas_decimais_e_recusada() =>
        AssertRecusado(
            ComVendedor(new DadosVendedor { MetaMensal = 1000.555m }),
            "Vendedor.MetaMensal.CasasDecimais", "A meta mensal tem no máximo 2 casas decimais.", "Vendedor.MetaMensal");

    // Datas (RN-18): de 01/01/1900 a 31/12 do ano seguinte ao atual (Hoje = 23/12/2026, então até 31/12/2027).

    [Fact]
    [Trait("CA", "CA-122")]
    public void Inativacao_no_mesmo_dia_da_admissao_e_aceita()
    {
        Vendedor? vendedor = Cadastrar(ComVendedor(new DadosVendedor
        {
            DataAdmissao = new DateOnly(2026, 3, 1),
            DataInativacao = new DateOnly(2026, 3, 1),
        })).Vendedor;

        Assert.NotNull(vendedor);
        Assert.Equal(new DateOnly(2026, 3, 1), vendedor.DataAdmissao);
        Assert.Equal(new DateOnly(2026, 3, 1), vendedor.DataInativacao);
    }

    [Fact]
    [Trait("CA", "CA-123")]
    public void Inativacao_anterior_a_admissao_e_recusada() =>
        AssertRecusado(
            ComVendedor(new DadosVendedor { DataAdmissao = new DateOnly(2026, 3, 1), DataInativacao = new DateOnly(2026, 2, 28) }),
            "Vendedor.DataInativacao.AnteriorAdmissao", "A data de inativação não pode ser anterior à data de admissão.", "Vendedor.DataInativacao");

    [Fact]
    public void Inativacao_fora_da_faixa_e_anterior_a_admissao_recebe_so_o_erro_da_faixa() =>
        AssertRecusado(
            ComVendedor(new DadosVendedor { DataAdmissao = new DateOnly(2026, 3, 1), DataInativacao = new DateOnly(1899, 12, 31) }),
            "Vendedor.DataInativacao.ForaDoIntervalo",
            "A data de inativação deve estar entre 01/01/1900 e 31/12 do ano seguinte ao atual.",
            "Vendedor.DataInativacao");

    [Theory]
    [Trait("CA", "CA-482")]
    [Trait("CA", "CA-484")]
    [InlineData(1900, 1, 1)]
    [InlineData(2027, 12, 31)]
    public void Admissao_nos_limites_da_faixa_e_aceita(int ano, int mes, int dia)
    {
        DateOnly data = new(ano, mes, dia);
        Assert.Equal(data, Cadastrar(ComVendedor(new DadosVendedor { DataAdmissao = data })).Vendedor?.DataAdmissao);
    }

    [Theory]
    [Trait("CA", "CA-483")]
    [Trait("CA", "CA-485")]
    [InlineData(1899, 12, 31)]
    [InlineData(2028, 1, 1)]
    public void Admissao_fora_da_faixa_e_recusada(int ano, int mes, int dia) =>
        AssertRecusado(
            ComVendedor(new DadosVendedor { DataAdmissao = new DateOnly(ano, mes, dia) }),
            "Vendedor.DataAdmissao.ForaDoIntervalo",
            "A data de admissão do vendedor deve estar entre 01/01/1900 e 31/12 do ano seguinte ao atual.",
            "Vendedor.DataAdmissao");

    [Theory]
    [Trait("CA", "CA-486")]
    [Trait("CA", "CA-488")]
    [InlineData(1900, 1, 1)]
    [InlineData(2027, 12, 31)]
    public void Inativacao_sem_admissao_nos_limites_da_faixa_e_aceita(int ano, int mes, int dia)
    {
        DateOnly data = new(ano, mes, dia);
        Assert.Equal(data, Cadastrar(ComVendedor(new DadosVendedor { DataInativacao = data })).Vendedor?.DataInativacao);
    }

    [Theory]
    [Trait("CA", "CA-487")]
    [Trait("CA", "CA-489")]
    [InlineData(1899, 12, 31)]
    [InlineData(2028, 1, 1)]
    public void Inativacao_sem_admissao_fora_da_faixa_e_recusada(int ano, int mes, int dia) =>
        AssertRecusado(
            ComVendedor(new DadosVendedor { DataInativacao = new DateOnly(ano, mes, dia) }),
            "Vendedor.DataInativacao.ForaDoIntervalo",
            "A data de inativação deve estar entre 01/01/1900 e 31/12 do ano seguinte ao atual.",
            "Vendedor.DataInativacao");

    // Situação (RN-18): a marcação "vendedor ativo" define a situação; a data de inativação é só registro.

    [Fact]
    public void Vendedor_inativo_sem_data_de_inativacao_e_aceito()
    {
        Vendedor? vendedor = Cadastrar(ComVendedor(new DadosVendedor { Ativo = false })).Vendedor;

        Assert.NotNull(vendedor);
        Assert.False(vendedor.Ativo);
        Assert.Null(vendedor.DataInativacao);
    }

    [Fact]
    public void Vendedor_ativo_com_data_de_inativacao_continua_ativo()
    {
        Vendedor? vendedor = Cadastrar(ComVendedor(new DadosVendedor { DataInativacao = new DateOnly(2026, 3, 10) })).Vendedor;

        Assert.NotNull(vendedor);
        Assert.True(vendedor.Ativo);
        Assert.Equal(new DateOnly(2026, 3, 10), vendedor.DataInativacao);
    }
}
