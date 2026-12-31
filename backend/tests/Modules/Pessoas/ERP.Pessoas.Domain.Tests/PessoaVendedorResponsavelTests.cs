using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaVendedorResponsavelTests
{
    // Vendedor responsável no ciclo de vida (RN-16, RN-26, RN-27 e RN-29): manter não é substituir, a reinclusão verifica de novo e a autoindicação é verificada pelo domínio.

    private const string CodigoInapto = "Cliente.VendedorResponsavel.Inapto";
    private const string MensagemInapto =
        "O vendedor responsável deve ser uma pessoa ativa da mesma empresa, com o papel Vendedor ativo.";

    private static readonly Guid _vendedorB = Guid.CreateVersion7();
    private static readonly Guid _vendedorC = Guid.CreateVersion7();

    [Fact]
    [Trait("CA", "CA-95")]
    public void Pessoa_apta_indicada_como_o_seu_proprio_vendedor_e_aceita()
    {
        Pessoa pessoa = ClienteVendedora();

        Assert.True(pessoa.AlterarCliente(Indicando(pessoa.Id, apto: false)).IsSuccess);

        Assert.Equal(pessoa.Id, pessoa.Cliente!.VendedorResponsavelId);
    }

    [Theory]
    [InlineData("VendedorInativo")]
    [InlineData("PessoaBloqueada")]
    [InlineData("SemVendedor")]
    [InlineData("VendedorRetirado")]
    public void Autoindicacao_sem_aptidao_e_recusada_mesmo_com_a_verificacao_favoravel(string caso)
    {
        Pessoa pessoa = caso switch
        {
            "VendedorInativo" => ClienteVendedora(new DadosVendedor { Ativo = false }),
            "PessoaBloqueada" => Cadastrar(DadosPessoaValidos.Criar() with
            {
                Situacao = SituacaoPessoa.Bloqueada,
                Cliente = new DadosCliente(),
                Vendedor = new DadosVendedor(),
            }),
            "SemVendedor" => Cadastrar(DadosPessoaValidos.Criar() with { Cliente = new DadosCliente() }),
            _ => ClienteVendedora(),
        };
        if (caso == "VendedorRetirado")
        {
            Assert.True(pessoa.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess);
        }

        AssertRecusado(pessoa.AlterarCliente(Indicando(pessoa.Id, apto: true)), CodigoInapto, MensagemInapto, "VendedorResponsavelId");
        Assert.Null(pessoa.Cliente!.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-338")]
    [Trait("CA", "CA-339")]
    public void Indicacao_de_vendedor_inapto_e_recusada_e_o_cliente_continua_sem_vendedor()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Cliente = new DadosCliente() });

        AssertRecusado(pessoa.AlterarCliente(Indicando(_vendedorB, apto: false)), CodigoInapto, MensagemInapto, "VendedorResponsavelId");
        Assert.Null(pessoa.Cliente!.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-340")]
    [Trait("CA", "CA-348")]
    [Trait("CA", "CA-349")]
    public void Reinclusao_com_o_vendedor_guardado_inapto_e_recusada_e_o_papel_continua_retirado()
    {
        Pessoa pessoa = ClienteRetiradoComVendedorB();

        AssertRecusado(pessoa.IncluirCliente(Indicando(_vendedorB, apto: false)), CodigoInapto, MensagemInapto, "VendedorResponsavelId");
        Assert.True(pessoa.Cliente!.Retirado);
        Assert.Equal(_vendedorB, pessoa.Cliente.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-341")]
    public void Reinclusao_com_o_vendedor_trocado_por_um_apto_e_aceita()
    {
        Pessoa pessoa = ClienteRetiradoComVendedorB();

        Assert.True(pessoa.IncluirCliente(Indicando(_vendedorC, apto: true)).IsSuccess);

        Assert.False(pessoa.Cliente!.Retirado);
        Assert.Equal(_vendedorC, pessoa.Cliente.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-342")]
    public void Reinclusao_sem_vendedor_responsavel_e_aceita()
    {
        Pessoa pessoa = ClienteRetiradoComVendedorB();

        Assert.True(pessoa.IncluirCliente(new DadosCliente()).IsSuccess);

        Assert.False(pessoa.Cliente!.Retirado);
        Assert.Null(pessoa.Cliente.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-343")]
    public void Substituicao_por_vendedor_inapto_e_recusada_e_o_cliente_continua_com_o_anterior()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Cliente = Indicando(_vendedorC, apto: true) });

        AssertRecusado(pessoa.AlterarCliente(Indicando(_vendedorB, apto: false)), CodigoInapto, MensagemInapto, "VendedorResponsavelId");
        Assert.Equal(_vendedorC, pessoa.Cliente!.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-344")]
    [Trait("CA", "CA-345")]
    public void Alteracao_mantendo_o_vendedor_que_ficou_inapto_e_aceita()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Cliente = Indicando(_vendedorB, apto: true) });

        Assert.True(pessoa.AlterarCliente(Indicando(_vendedorB, apto: false) with { LimiteCredito = 800.00m }).IsSuccess);

        Assert.Equal(800.00m, pessoa.Cliente!.LimiteCredito);
        Assert.Equal(_vendedorB, pessoa.Cliente.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-355")]
    public void Retirada_do_vendedor_que_e_o_seu_proprio_vendedor_responsavel_e_recusada()
    {
        Pessoa pessoa = ProprioVendedor();

        AssertRecusado(
            pessoa.RetirarVendedor(possuiOutrosClientesVinculados: false),
            "Vendedor.ClientesVinculados",
            "O vendedor possui clientes vinculados; substitua ou remova o vendedor responsável desses clientes antes.",
            campo: null);
        Assert.False(pessoa.Vendedor!.Retirado);
        Assert.Equal(pessoa.Id, pessoa.Cliente!.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-356")]
    public void Remocao_do_proprio_vinculo_seguida_da_retirada_do_vendedor_e_aceita()
    {
        Pessoa pessoa = ProprioVendedor();

        Assert.True(pessoa.AlterarCliente(new DadosCliente()).IsSuccess);
        Assert.True(pessoa.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess);

        Assert.True(pessoa.Vendedor!.Retirado);
        Assert.False(pessoa.Cliente!.Retirado);
        Assert.Null(pessoa.Cliente.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-358")]
    public void Troca_do_proprio_vinculo_por_vendedor_apto_seguida_da_retirada_do_vendedor_e_aceita()
    {
        Pessoa pessoa = ProprioVendedor();

        Assert.True(pessoa.AlterarCliente(Indicando(_vendedorC, apto: true)).IsSuccess);
        Assert.True(pessoa.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess);

        Assert.True(pessoa.Vendedor!.Retirado);
        Assert.Equal(_vendedorC, pessoa.Cliente!.VendedorResponsavelId);
    }

    // O "tudo ou nada" da operação conjunta é da Application (Etapa 06): no domínio, a primeira parte já é recusada.
    [Fact]
    [Trait("CA", "CA-359")]
    public void Troca_do_proprio_vinculo_por_vendedor_inapto_e_recusada_e_nada_muda()
    {
        Pessoa pessoa = ProprioVendedor();

        AssertRecusado(pessoa.AlterarCliente(Indicando(_vendedorC, apto: false)), CodigoInapto, MensagemInapto, "VendedorResponsavelId");

        Assert.False(pessoa.Vendedor!.Retirado);
        Assert.Equal(pessoa.Id, pessoa.Cliente!.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-357")]
    public void Exclusao_de_quem_e_o_seu_proprio_vendedor_preserva_o_vinculo()
    {
        Pessoa pessoa = ProprioVendedor();

        Assert.True(pessoa.Excluir(possuiClientesVinculados: false).IsSuccess);

        Assert.True(pessoa.Excluida);
        Assert.Equal(pessoa.Id, pessoa.Cliente!.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-364")]
    public void Restauracao_de_quem_e_o_seu_proprio_vendedor_mantem_o_vinculo()
    {
        Pessoa pessoa = ProprioVendedor();
        Excluir(pessoa);

        Assert.True(pessoa.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: false).IsSuccess);

        Assert.False(pessoa.Excluida);
        Assert.Equal(pessoa.Id, pessoa.Cliente!.VendedorResponsavelId);
    }

    private static DadosCliente Indicando(Guid vendedorId, bool apto) =>
        new() { VendedorResponsavelId = vendedorId, VendedorResponsavelApto = apto };

    private static Pessoa ClienteVendedora(DadosVendedor? vendedor = null) =>
        Cadastrar(DadosPessoaValidos.Criar() with { Cliente = new DadosCliente(), Vendedor = vendedor ?? new DadosVendedor() });

    // A autoindicação só se monta depois do cadastro, porque o Id é gerado no domínio.
    private static Pessoa ProprioVendedor()
    {
        Pessoa pessoa = ClienteVendedora();
        Assert.True(pessoa.AlterarCliente(Indicando(pessoa.Id, apto: false)).IsSuccess);
        return pessoa;
    }

    private static Pessoa ClienteRetiradoComVendedorB()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Cliente = Indicando(_vendedorB, apto: true) });
        Assert.True(pessoa.RetirarCliente().IsSuccess);
        return pessoa;
    }
}
