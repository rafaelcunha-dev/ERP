using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaClienteTests
{
    private static readonly Guid _vendedorId = Guid.CreateVersion7();

    private static DadosCadastroPessoa ComCliente(DadosCliente cliente) =>
        DadosPessoaValidos.Criar() with { Cliente = cliente };

    // Padrões e dados guardados (RN-16).

    [Fact]
    [Trait("CA", "CA-84")]
    public void Cliente_sem_dados_comerciais_fica_com_os_padroes()
    {
        Cliente? cliente = Cadastrar(ComCliente(new DadosCliente())).Cliente;

        Assert.NotNull(cliente);
        Assert.Equal(0m, cliente.LimiteCredito);
        Assert.Equal(0m, cliente.DescontoFixo);
        Assert.Null(cliente.CondicaoPagamentoId);
        Assert.False(cliente.BloqueioAutomaticoAtraso);
        Assert.Null(cliente.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-85")]
    public void Limite_e_desconto_informados_sao_guardados_no_cliente()
    {
        Cliente? cliente = Cadastrar(ComCliente(new DadosCliente { LimiteCredito = 1500.00m, DescontoFixo = 5.00m })).Cliente;

        Assert.NotNull(cliente);
        Assert.Equal(1500.00m, cliente.LimiteCredito);
        Assert.Equal(5.00m, cliente.DescontoFixo);
    }

    // Limite de crédito (RN-16).

    [Fact]
    [Trait("CA", "CA-86")]
    public void Limite_de_credito_zero_e_aceito() =>
        Assert.Equal(0.00m, Cadastrar(ComCliente(new DadosCliente { LimiteCredito = 0.00m })).Cliente?.LimiteCredito);

    [Fact]
    [Trait("CA", "CA-87")]
    public void Limite_de_credito_negativo_e_recusado() =>
        AssertRecusado(
            ComCliente(new DadosCliente { LimiteCredito = -0.01m }),
            "Cliente.LimiteCredito.ForaDoIntervalo", "O limite de crédito deve estar entre 0,00 e 9.999.999.999.999,99.", "Cliente.LimiteCredito");

    [Fact]
    [Trait("CA", "CA-88")]
    public void Limite_de_credito_maximo_e_aceito() =>
        Assert.Equal(
            9_999_999_999_999.99m,
            Cadastrar(ComCliente(new DadosCliente { LimiteCredito = 9_999_999_999_999.99m })).Cliente?.LimiteCredito);

    [Fact]
    [Trait("CA", "CA-88")]
    public void Limite_de_credito_acima_do_maximo_e_recusado() =>
        AssertRecusado(
            ComCliente(new DadosCliente { LimiteCredito = 10_000_000_000_000.00m }),
            "Cliente.LimiteCredito.ForaDoIntervalo", "O limite de crédito deve estar entre 0,00 e 9.999.999.999.999,99.", "Cliente.LimiteCredito");

    [Fact]
    public void Limite_de_credito_com_mais_de_2_casas_decimais_e_recusado() =>
        AssertRecusado(
            ComCliente(new DadosCliente { LimiteCredito = 1500.555m }),
            "Cliente.LimiteCredito.CasasDecimais", "O limite de crédito tem no máximo 2 casas decimais.", "Cliente.LimiteCredito");

    [Fact]
    public void Limite_de_credito_com_zeros_a_direita_alem_de_2_casas_e_aceito() =>
        Assert.Equal(1500.50m, Cadastrar(ComCliente(new DadosCliente { LimiteCredito = 1500.500m })).Cliente?.LimiteCredito);

    // Desconto fixo (RN-16).

    [Fact]
    [Trait("CA", "CA-89")]
    public void Desconto_fixo_zero_ou_cem_e_aceito()
    {
        Assert.Equal(0.00m, Cadastrar(ComCliente(new DadosCliente { DescontoFixo = 0.00m })).Cliente?.DescontoFixo);
        Assert.Equal(100.00m, Cadastrar(ComCliente(new DadosCliente { DescontoFixo = 100.00m })).Cliente?.DescontoFixo);
    }

    [Fact]
    [Trait("CA", "CA-90")]
    public void Desconto_fixo_abaixo_de_zero_ou_acima_de_cem_e_recusado()
    {
        AssertRecusado(
            ComCliente(new DadosCliente { DescontoFixo = -0.01m }),
            "Cliente.DescontoFixo.ForaDoIntervalo", "O desconto fixo deve estar entre 0,00 e 100,00.", "Cliente.DescontoFixo");
        AssertRecusado(
            ComCliente(new DadosCliente { DescontoFixo = 100.01m }),
            "Cliente.DescontoFixo.ForaDoIntervalo", "O desconto fixo deve estar entre 0,00 e 100,00.", "Cliente.DescontoFixo");
    }

    [Fact]
    public void Desconto_fixo_com_mais_de_2_casas_decimais_e_recusado() =>
        AssertRecusado(
            ComCliente(new DadosCliente { DescontoFixo = 5.555m }),
            "Cliente.DescontoFixo.CasasDecimais", "O desconto fixo tem no máximo 2 casas decimais.", "Cliente.DescontoFixo");

    // Vendedor responsável (RN-16): o domínio recebe o resultado da verificação feita pela Application.

    [Fact]
    [Trait("CA", "CA-94")]
    public void Cliente_sem_vendedor_responsavel_e_aceito_mesmo_sem_a_verificacao() =>
        Assert.Null(
            Cadastrar(ComCliente(new DadosCliente { LimiteCredito = 100.00m, VendedorResponsavelApto = false }))
                .Cliente?.VendedorResponsavelId);

    [Fact]
    [Trait("CA", "CA-91")]
    public void Vendedor_responsavel_apto_e_aceito_e_guardado() =>
        Assert.Equal(
            _vendedorId,
            Cadastrar(ComCliente(new DadosCliente { VendedorResponsavelId = _vendedorId, VendedorResponsavelApto = true }))
                .Cliente?.VendedorResponsavelId);

    [Fact]
    [Trait("CA", "CA-92")]
    [Trait("CA", "CA-93")]
    [Trait("CA", "CA-336")]
    [Trait("CA", "CA-337")]
    public void Vendedor_responsavel_inapto_e_recusado() =>
        AssertRecusado(
            ComCliente(new DadosCliente { VendedorResponsavelId = _vendedorId, VendedorResponsavelApto = false }),
            "Cliente.VendedorResponsavel.Inapto",
            "O vendedor responsável deve ser uma pessoa ativa da mesma empresa, com o papel Vendedor ativo.",
            "Cliente.VendedorResponsavelId");

    // Ordem dos erros entre campos.

    [Fact]
    public void Erros_do_cliente_vem_depois_do_documento_na_ordem_dos_requisitos()
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(
            DadosPessoaValidos.Criar() with
            {
                Documento = "123",
                Cliente = new DadosCliente
                {
                    LimiteCredito = -1m,
                    DescontoFixo = 101m,
                    VendedorResponsavelId = _vendedorId,
                },
            },
            DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        Assert.Equal(
            [
                new Error("Documento.QuantidadeDeDigitos", "O CPF deve ter 11 dígitos.", field: "Documento"),
                new Error("Cliente.LimiteCredito.ForaDoIntervalo", "O limite de crédito deve estar entre 0,00 e 9.999.999.999.999,99.", field: "Cliente.LimiteCredito"),
                new Error("Cliente.DescontoFixo.ForaDoIntervalo", "O desconto fixo deve estar entre 0,00 e 100,00.", field: "Cliente.DescontoFixo"),
                new Error(
                    "Cliente.VendedorResponsavel.Inapto",
                    "O vendedor responsável deve ser uma pessoa ativa da mesma empresa, com o papel Vendedor ativo.", field: "Cliente.VendedorResponsavelId"),
            ],
            resultado.Errors);
    }
}
