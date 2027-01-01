using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaColaboradorTests
{
    private static DadosCadastroPessoa ComColaborador(DadosColaborador colaborador) =>
        DadosPessoaValidos.Criar() with { Colaborador = colaborador };

    // Padrões e dados guardados (RN-20).

    [Fact]
    [Trait("CA", "CA-141")]
    public void Colaborador_sem_dados_fica_sem_cargo_sem_salario_e_sem_admissao()
    {
        Colaborador? colaborador = Cadastrar(ComColaborador(new DadosColaborador())).Colaborador;

        Assert.NotNull(colaborador);
        Assert.Null(colaborador.Cargo);
        Assert.Null(colaborador.Salario);
        Assert.Null(colaborador.DataAdmissao);
    }

    [Fact]
    [Trait("CA", "CA-142")]
    public void Cargo_salario_e_admissao_informados_sao_guardados_no_colaborador()
    {
        Colaborador? colaborador = Cadastrar(ComColaborador(new DadosColaborador
        {
            Cargo = "Caixa",
            Salario = 2500.00m,
            DataAdmissao = new DateOnly(2026, 3, 1),
        })).Colaborador;

        Assert.NotNull(colaborador);
        Assert.Equal("Caixa", colaborador.Cargo);
        Assert.Equal(2500.00m, colaborador.Salario);
        Assert.Equal(new DateOnly(2026, 3, 1), colaborador.DataAdmissao);
    }

    [Fact]
    [Trait("CA", "CA-143")]
    public void Colaborador_sem_usuario_de_acesso_e_aceito() =>
        Assert.NotNull(Cadastrar(ComColaborador(new DadosColaborador { Cargo = "Estoquista" })).Colaborador);

    // Cargo (RN-20): normalização da RN-02.

    [Fact]
    [Trait("CA", "CA-144")]
    public void Cargo_e_guardado_normalizado() =>
        Assert.Equal(
            "Auxiliar Administrativo",
            Cadastrar(ComColaborador(new DadosColaborador { Cargo = " Auxiliar  Administrativo " })).Colaborador?.Cargo);

    [Fact]
    public void Cargo_so_com_espacos_fica_como_nao_informado() =>
        Assert.Null(Cadastrar(ComColaborador(new DadosColaborador { Cargo = "   " })).Colaborador?.Cargo);

    [Fact]
    [Trait("CA", "CA-481")]
    public void Cargo_com_150_caracteres_e_aceito()
    {
        string cargo = new('a', 150);
        Assert.Equal(cargo, Cadastrar(ComColaborador(new DadosColaborador { Cargo = cargo })).Colaborador?.Cargo);
    }

    [Fact]
    [Trait("CA", "CA-145")]
    public void Cargo_com_151_caracteres_e_recusado() =>
        AssertRecusado(
            ComColaborador(new DadosColaborador { Cargo = new string('a', 151) }),
            "Colaborador.Cargo.TamanhoMaximo", "O cargo tem no máximo 150 caracteres.", "Colaborador.Cargo");

    // Salário (RN-20): sem valor padrão.

    [Fact]
    [Trait("CA", "CA-146")]
    public void Salario_nao_informado_fica_como_nao_informado() =>
        Assert.Null(Cadastrar(ComColaborador(new DadosColaborador { Cargo = "Caixa" })).Colaborador?.Salario);

    [Fact]
    [Trait("CA", "CA-147")]
    public void Salario_negativo_e_recusado() =>
        AssertRecusado(
            ComColaborador(new DadosColaborador { Salario = -0.01m }),
            "Colaborador.Salario.ForaDoIntervalo", "O salário deve estar entre 0,00 e 9.999.999.999.999,99.", "Colaborador.Salario");

    [Fact]
    [Trait("CA", "CA-148")]
    public void Salario_maximo_e_aceito() =>
        Assert.Equal(
            9_999_999_999_999.99m,
            Cadastrar(ComColaborador(new DadosColaborador { Salario = 9_999_999_999_999.99m })).Colaborador?.Salario);

    [Fact]
    [Trait("CA", "CA-148")]
    public void Salario_acima_do_maximo_e_recusado() =>
        AssertRecusado(
            ComColaborador(new DadosColaborador { Salario = 10_000_000_000_000.00m }),
            "Colaborador.Salario.ForaDoIntervalo", "O salário deve estar entre 0,00 e 9.999.999.999.999,99.", "Colaborador.Salario");

    [Fact]
    [Trait("CA", "CA-149")]
    public void Salario_com_mais_de_2_casas_decimais_e_recusado() =>
        AssertRecusado(
            ComColaborador(new DadosColaborador { Salario = 2500.555m }),
            "Colaborador.Salario.CasasDecimais", "O salário tem no máximo 2 casas decimais.", "Colaborador.Salario");

    // Data de admissão (RN-20): de 01/01/1900 a 31/12 do ano seguinte ao atual (Hoje = 23/12/2026, então até 31/12/2027).

    [Theory]
    [Trait("CA", "CA-150")]
    [Trait("CA", "CA-490")]
    [Trait("CA", "CA-492")]
    [InlineData(2024, 2, 29)]
    [InlineData(1900, 1, 1)]
    [InlineData(2027, 12, 31)]
    public void Admissao_valida_dentro_da_faixa_e_aceita(int ano, int mes, int dia)
    {
        DateOnly data = new(ano, mes, dia);
        Assert.Equal(data, Cadastrar(ComColaborador(new DadosColaborador { DataAdmissao = data })).Colaborador?.DataAdmissao);
    }

    [Theory]
    [Trait("CA", "CA-491")]
    [Trait("CA", "CA-493")]
    [InlineData(1899, 12, 31)]
    [InlineData(2028, 1, 1)]
    public void Admissao_fora_da_faixa_e_recusada(int ano, int mes, int dia) =>
        AssertRecusado(
            ComColaborador(new DadosColaborador { DataAdmissao = new DateOnly(ano, mes, dia) }),
            "Colaborador.DataAdmissao.ForaDoIntervalo",
            "A data de admissão do colaborador deve estar entre 01/01/1900 e 31/12 do ano seguinte ao atual.",
            "Colaborador.DataAdmissao");
}
