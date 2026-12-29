using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaFornecedorTests
{
    private static DadosCadastroPessoa ComFornecedor(DadosFornecedor fornecedor) =>
        DadosPessoaValidos.Criar() with { Fornecedor = fornecedor };

    // Padrões e dados guardados (RN-17).

    [Fact]
    [Trait("CA", "CA-96")]
    public void Fornecedor_sem_dados_de_fornecimento_fica_com_os_padroes()
    {
        Fornecedor? fornecedor = Cadastrar(ComFornecedor(new DadosFornecedor())).Fornecedor;

        Assert.NotNull(fornecedor);
        Assert.Equal(0, fornecedor.PrazoEntregaDias);
        Assert.Equal(0m, fornecedor.PedidoMinimo);
        Assert.Equal(TipoFrete.Nenhum, fornecedor.FretePadrao);
        Assert.Null(fornecedor.ChavePix);
    }

    [Fact]
    [Trait("CA", "CA-97")]
    public void Dados_de_fornecimento_informados_sao_guardados_no_fornecedor()
    {
        Fornecedor? fornecedor = Cadastrar(ComFornecedor(new DadosFornecedor
        {
            PrazoEntregaDias = 7,
            PedidoMinimo = 500.00m,
            FretePadrao = TipoFrete.Cif,
            ChavePix = "empresa@exemplo.com",
        })).Fornecedor;

        Assert.NotNull(fornecedor);
        Assert.Equal(7, fornecedor.PrazoEntregaDias);
        Assert.Equal(500.00m, fornecedor.PedidoMinimo);
        Assert.Equal(TipoFrete.Cif, fornecedor.FretePadrao);
        Assert.Equal("empresa@exemplo.com", fornecedor.ChavePix);
    }

    // Frete padrão (RN-17).

    [Fact]
    [Trait("CA", "CA-98")]
    public void Frete_fora_de_nenhum_cif_ou_fob_e_recusado() =>
        AssertRecusado(
            ComFornecedor(new DadosFornecedor { FretePadrao = (TipoFrete)99 }),
            "Fornecedor.FretePadrao.Invalido", "O frete padrão é inválido.", "Fornecedor.FretePadrao");

    // Prazo de entrega (RN-17).

    [Theory]
    [Trait("CA", "CA-99")]
    [Trait("CA", "CA-102")]
    [InlineData(0)]
    [InlineData(int.MaxValue)]
    public void Prazo_de_entrega_entre_zero_e_o_maximo_e_aceito(int prazo) =>
        Assert.Equal(prazo, Cadastrar(ComFornecedor(new DadosFornecedor { PrazoEntregaDias = prazo })).Fornecedor?.PrazoEntregaDias);

    [Fact]
    [Trait("CA", "CA-100")]
    public void Prazo_de_entrega_negativo_e_recusado() =>
        AssertRecusado(
            ComFornecedor(new DadosFornecedor { PrazoEntregaDias = -1 }),
            "Fornecedor.PrazoEntrega.ForaDoIntervalo", "O prazo de entrega deve estar entre 0 e 2.147.483.647 dias.", "Fornecedor.PrazoEntregaDias");

    // Pedido mínimo (RN-17).

    [Fact]
    [Trait("CA", "CA-103")]
    public void Pedido_minimo_zero_e_aceito() =>
        Assert.Equal(0.00m, Cadastrar(ComFornecedor(new DadosFornecedor { PedidoMinimo = 0.00m })).Fornecedor?.PedidoMinimo);

    [Fact]
    [Trait("CA", "CA-104")]
    public void Pedido_minimo_negativo_e_recusado() =>
        AssertRecusado(
            ComFornecedor(new DadosFornecedor { PedidoMinimo = -0.01m }),
            "Fornecedor.PedidoMinimo.ForaDoIntervalo", "O pedido mínimo deve estar entre 0,00 e 9.999.999.999.999,99.", "Fornecedor.PedidoMinimo");

    [Fact]
    [Trait("CA", "CA-105")]
    public void Pedido_minimo_maximo_e_aceito() =>
        Assert.Equal(
            9_999_999_999_999.99m,
            Cadastrar(ComFornecedor(new DadosFornecedor { PedidoMinimo = 9_999_999_999_999.99m })).Fornecedor?.PedidoMinimo);

    [Fact]
    [Trait("CA", "CA-105")]
    public void Pedido_minimo_acima_do_maximo_e_recusado() =>
        AssertRecusado(
            ComFornecedor(new DadosFornecedor { PedidoMinimo = 10_000_000_000_000.00m }),
            "Fornecedor.PedidoMinimo.ForaDoIntervalo", "O pedido mínimo deve estar entre 0,00 e 9.999.999.999.999,99.", "Fornecedor.PedidoMinimo");

    [Fact]
    [Trait("CA", "CA-106")]
    public void Pedido_minimo_com_mais_de_2_casas_decimais_e_recusado() =>
        AssertRecusado(
            ComFornecedor(new DadosFornecedor { PedidoMinimo = 500.555m }),
            "Fornecedor.PedidoMinimo.CasasDecimais", "O pedido mínimo tem no máximo 2 casas decimais.", "Fornecedor.PedidoMinimo");

    // Chave PIX (RN-17): só os espaços das pontas são removidos.

    [Fact]
    [Trait("CA", "CA-107")]
    public void Chave_pix_e_guardada_sem_os_espacos_das_pontas() =>
        Assert.Equal(
            "empresa@exemplo.com",
            Cadastrar(ComFornecedor(new DadosFornecedor { ChavePix = " empresa@exemplo.com " })).Fornecedor?.ChavePix);

    [Fact]
    public void Chave_pix_mantem_os_espacos_repetidos_do_meio() =>
        Assert.Equal(
            "chave  com  espacos",
            Cadastrar(ComFornecedor(new DadosFornecedor { ChavePix = " chave  com  espacos " })).Fornecedor?.ChavePix);

    [Theory]
    [Trait("CA", "CA-108")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Chave_pix_nao_informada_ou_so_com_espacos_fica_como_nao_informada(string? valor) =>
        Assert.Null(Cadastrar(ComFornecedor(new DadosFornecedor { ChavePix = valor })).Fornecedor?.ChavePix);

    [Fact]
    [Trait("CA", "CA-476")]
    public void Chave_pix_com_150_caracteres_e_aceita()
    {
        string chave = new('a', 150);
        Assert.Equal(chave, Cadastrar(ComFornecedor(new DadosFornecedor { ChavePix = chave })).Fornecedor?.ChavePix);
    }

    [Fact]
    [Trait("CA", "CA-109")]
    public void Chave_pix_com_151_caracteres_e_recusada() =>
        AssertRecusado(
            ComFornecedor(new DadosFornecedor { ChavePix = new string('a', 151) }),
            "Fornecedor.ChavePix.TamanhoMaximo", "A chave PIX tem no máximo 150 caracteres.", "Fornecedor.ChavePix");
}
