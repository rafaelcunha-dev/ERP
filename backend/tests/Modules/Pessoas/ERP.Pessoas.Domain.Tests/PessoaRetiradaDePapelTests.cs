using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaRetiradaDePapelTests
{
    // Inclusão, alteração, retirada e reinclusão de papel numa pessoa existente (RN-15 e RN-29).

    [Fact]
    [Trait("CA", "CA-82")]
    public void Pessoa_fornecedora_que_passa_a_cliente_mantem_os_dados_comuns()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            Documento = "529.982.247-25",
            Fornecedor = new DadosFornecedor(),
        });

        Assert.True(pessoa.IncluirCliente(new DadosCliente()).IsSuccess);

        Assert.NotNull(pessoa.Cliente);
        Assert.False(pessoa.Cliente.Retirado);
        Assert.Equal("Maria Silva", pessoa.Nome);
        Assert.Equal("52998224725", pessoa.Documento!.Numero);
        Assert.Equal("maria@empresa.com", pessoa.Email);
    }

    [Fact]
    [Trait("CA", "CA-83")]
    public void Retirada_do_cliente_preserva_os_dados_comuns_e_o_fornecedor()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            Cliente = new DadosCliente(),
            Fornecedor = new DadosFornecedor { PrazoEntregaDias = 10 },
        });
        Fornecedor fornecedor = pessoa.Fornecedor!;

        Assert.True(pessoa.RetirarCliente().IsSuccess);

        Assert.True(pessoa.Cliente!.Retirado);
        Assert.Same(fornecedor, pessoa.Fornecedor);
        Assert.False(fornecedor.Retirado);
        Assert.Equal(10, fornecedor.PrazoEntregaDias);
        Assert.Equal("Maria Silva", pessoa.Nome);
    }

    [Fact]
    [Trait("CA", "CA-314")]
    public void Retirada_do_unico_papel_deixa_a_pessoa_cadastrada_sem_papel_exercido()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Cliente = new DadosCliente() });

        Assert.True(pessoa.RetirarCliente().IsSuccess);

        Assert.True(pessoa.Cliente!.Retirado);
        Assert.False(pessoa.Excluida);
        Assert.Null(pessoa.Fornecedor);
        Assert.Null(pessoa.Vendedor);
        Assert.Null(pessoa.Transportadora);
        Assert.Null(pessoa.Colaborador);
    }

    [Fact]
    [Trait("CA", "CA-315")]
    public void Reinclusao_sem_alterar_os_dados_recupera_os_dados_guardados()
    {
        Pessoa pessoa = ClienteRetirado();
        Cliente cliente = pessoa.Cliente!;

        Assert.True(pessoa.IncluirCliente(_clienteGuardado).IsSuccess);

        Assert.Same(cliente, pessoa.Cliente);
        Assert.False(cliente.Retirado);
        Assert.Equal(1500.00m, cliente.LimiteCredito);
        Assert.Equal(5.00m, cliente.DescontoFixo);
    }

    [Fact]
    [Trait("CA", "CA-316")]
    public void Reinclusao_com_o_limite_alterado_aplica_o_novo_limite()
    {
        Pessoa pessoa = ClienteRetirado();

        Assert.True(pessoa.IncluirCliente(_clienteGuardado with { LimiteCredito = 2000.00m }).IsSuccess);

        Assert.False(pessoa.Cliente!.Retirado);
        Assert.Equal(2000.00m, pessoa.Cliente.LimiteCredito);
    }

    [Fact]
    [Trait("CA", "CA-317")]
    public void Reinclusao_com_desconto_invalido_e_recusada_e_o_papel_continua_retirado()
    {
        Pessoa pessoa = ClienteRetirado();

        AssertRecusado(
            pessoa.IncluirCliente(_clienteGuardado with { DescontoFixo = 100.01m }),
            "Cliente.DescontoFixo.ForaDoIntervalo", "O desconto fixo deve estar entre 0,00 e 100,00.", "DescontoFixo");

        Assert.True(pessoa.Cliente!.Retirado);
        Assert.Equal(1500.00m, pessoa.Cliente.LimiteCredito);
        Assert.Equal(5.00m, pessoa.Cliente.DescontoFixo);
    }

    [Fact]
    [Trait("CA", "CA-367")]
    public void Restauracao_com_cliente_retirado_nao_avalia_o_vendedor_guardado()
    {
        var vendedorB = Guid.CreateVersion7();
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            Cliente = new DadosCliente { VendedorResponsavelId = vendedorB, VendedorResponsavelApto = true },
        });
        Assert.True(pessoa.RetirarCliente().IsSuccess);
        Excluir(pessoa);

        Assert.True(pessoa.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: false).IsSuccess);

        Assert.False(pessoa.Excluida);
        Assert.True(pessoa.Cliente!.Retirado);
        Assert.Equal(vendedorB, pessoa.Cliente.VendedorResponsavelId);
    }

    // Regras comuns aos papéis (sem CA): "já é", "não é", substituição dos dados e guarda de excluída.

    [Theory]
    [InlineData("Cliente", "Cliente.JaExercido", "A pessoa já é cliente.")]
    [InlineData("Fornecedor", "Fornecedor.JaExercido", "A pessoa já é fornecedora.")]
    [InlineData("Transportadora", "Transportadora.JaExercido", "A pessoa já é transportadora.")]
    [InlineData("Colaborador", "Colaborador.JaExercido", "A pessoa já é colaboradora.")]
    public void Inclusao_de_papel_ja_exercido_e_recusada(string papel, string codigo, string mensagem)
    {
        Pessoa pessoa = Cadastrar(ComOsQuatroPapeis());

        AssertRecusado(Operar(pessoa, "Incluir" + papel), codigo, mensagem, campo: null);
    }

    [Theory]
    [InlineData("Alterar", "Cliente", "Cliente.NaoExercido", "A pessoa não é cliente.")]
    [InlineData("Alterar", "Fornecedor", "Fornecedor.NaoExercido", "A pessoa não é fornecedora.")]
    [InlineData("Alterar", "Transportadora", "Transportadora.NaoExercido", "A pessoa não é transportadora.")]
    [InlineData("Alterar", "Colaborador", "Colaborador.NaoExercido", "A pessoa não é colaboradora.")]
    [InlineData("Retirar", "Cliente", "Cliente.NaoExercido", "A pessoa não é cliente.")]
    [InlineData("Retirar", "Fornecedor", "Fornecedor.NaoExercido", "A pessoa não é fornecedora.")]
    [InlineData("Retirar", "Transportadora", "Transportadora.NaoExercido", "A pessoa não é transportadora.")]
    [InlineData("Retirar", "Colaborador", "Colaborador.NaoExercido", "A pessoa não é colaboradora.")]
    public void Alteracao_ou_retirada_de_papel_que_a_pessoa_nunca_teve_e_recusada(
        string operacao, string papel, string codigo, string mensagem) =>
        AssertRecusado(Operar(Cadastrar(DadosPessoaValidos.Criar()), operacao + papel), codigo, mensagem, campo: null);

    [Theory]
    [InlineData("Alterar")]
    [InlineData("Retirar")]
    public void Alteracao_ou_retirada_de_papel_retirado_e_recusada(string operacao)
    {
        Pessoa pessoa = ClienteRetirado();

        AssertRecusado(Operar(pessoa, operacao + "Cliente"), "Cliente.NaoExercido", "A pessoa não é cliente.", campo: null);
        Assert.True(pessoa.Cliente!.Retirado);
    }

    [Fact]
    public void Alteracao_dos_papeis_substitui_os_dados_e_mantem_o_mesmo_papel()
    {
        Pessoa pessoa = Cadastrar(ComOsQuatroPapeis());
        Cliente cliente = pessoa.Cliente!;
        Fornecedor fornecedor = pessoa.Fornecedor!;
        Transportadora transportadora = pessoa.Transportadora!;
        Colaborador colaborador = pessoa.Colaborador!;

        Assert.True(pessoa.AlterarCliente(new DadosCliente { LimiteCredito = 800.00m }).IsSuccess);
        Assert.True(pessoa.AlterarFornecedor(new DadosFornecedor { PrazoEntregaDias = 15 }).IsSuccess);
        Assert.True(pessoa.AlterarTransportadora(new DadosTransportadora { ContatoResponsavel = "Ana Lima" }).IsSuccess);
        Assert.True(pessoa.AlterarColaborador(new DadosColaborador { Cargo = "Analista" }, DadosPessoaValidos.Hoje).IsSuccess);

        Assert.Same(cliente, pessoa.Cliente);
        Assert.Equal(800.00m, cliente.LimiteCredito);
        Assert.Same(fornecedor, pessoa.Fornecedor);
        Assert.Equal(15, fornecedor.PrazoEntregaDias);
        Assert.Same(transportadora, pessoa.Transportadora);
        Assert.Equal("Ana Lima", transportadora.ContatoResponsavel);
        Assert.Same(colaborador, pessoa.Colaborador);
        Assert.Equal("Analista", colaborador.Cargo);
    }

    [Fact]
    public void Alteracao_de_papel_recusada_nao_altera_os_dados()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Cliente = _clienteGuardado });

        AssertRecusado(
            pessoa.AlterarCliente(_clienteGuardado with { LimiteCredito = 2000.00m, DescontoFixo = 100.01m }),
            "Cliente.DescontoFixo.ForaDoIntervalo", "O desconto fixo deve estar entre 0,00 e 100,00.", "DescontoFixo");

        Assert.Equal(1500.00m, pessoa.Cliente!.LimiteCredito);
        Assert.Equal(5.00m, pessoa.Cliente.DescontoFixo);
    }

    [Theory]
    [InlineData("IncluirCliente")]
    [InlineData("AlterarCliente")]
    [InlineData("RetirarCliente")]
    [InlineData("IncluirFornecedor")]
    [InlineData("AlterarFornecedor")]
    [InlineData("RetirarFornecedor")]
    [InlineData("IncluirTransportadora")]
    [InlineData("AlterarTransportadora")]
    [InlineData("RetirarTransportadora")]
    [InlineData("IncluirColaborador")]
    [InlineData("AlterarColaborador")]
    [InlineData("RetirarColaborador")]
    public void Operacao_de_papel_em_pessoa_excluida_e_recusada(string operacao)
    {
        Pessoa pessoa = Cadastrar(ComOsQuatroPapeis());
        Excluir(pessoa);

        AssertRecusado(
            Operar(pessoa, operacao), "Pessoa.Excluida", "A pessoa está excluída e precisa ser restaurada antes.", campo: null);
        Assert.False(pessoa.Cliente!.Retirado);
        Assert.Equal(0.00m, pessoa.Cliente.LimiteCredito);
        Assert.False(pessoa.Fornecedor!.Retirado);
        Assert.Equal(0, pessoa.Fornecedor.PrazoEntregaDias);
        Assert.False(pessoa.Transportadora!.Retirado);
        Assert.Null(pessoa.Transportadora.ContatoResponsavel);
        Assert.False(pessoa.Colaborador!.Retirado);
        Assert.Null(pessoa.Colaborador.Cargo);
    }

    private static readonly DadosCliente _clienteGuardado = new() { LimiteCredito = 1500.00m, DescontoFixo = 5.00m };

    private static Pessoa ClienteRetirado()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Cliente = _clienteGuardado });
        Assert.True(pessoa.RetirarCliente().IsSuccess);
        return pessoa;
    }

    private static DadosCadastroPessoa ComOsQuatroPapeis() => DadosPessoaValidos.Criar() with
    {
        Cliente = new DadosCliente(),
        Fornecedor = new DadosFornecedor(),
        Transportadora = new DadosTransportadora(),
        Colaborador = new DadosColaborador(),
    };

    // Cada operação com dados válidos que mudam o papel, para que só a regra testada possa recusá-la.
    private static Result Operar(Pessoa pessoa, string operacao) => operacao switch
    {
        "IncluirCliente" => pessoa.IncluirCliente(new DadosCliente()),
        "AlterarCliente" => pessoa.AlterarCliente(new DadosCliente { LimiteCredito = 800.00m }),
        "RetirarCliente" => pessoa.RetirarCliente(),
        "IncluirFornecedor" => pessoa.IncluirFornecedor(new DadosFornecedor()),
        "AlterarFornecedor" => pessoa.AlterarFornecedor(new DadosFornecedor { PrazoEntregaDias = 15 }),
        "RetirarFornecedor" => pessoa.RetirarFornecedor(),
        "IncluirTransportadora" => pessoa.IncluirTransportadora(new DadosTransportadora()),
        "AlterarTransportadora" => pessoa.AlterarTransportadora(new DadosTransportadora { ContatoResponsavel = "Ana Lima" }),
        "RetirarTransportadora" => pessoa.RetirarTransportadora(),
        "IncluirColaborador" => pessoa.IncluirColaborador(new DadosColaborador(), DadosPessoaValidos.Hoje),
        "AlterarColaborador" => pessoa.AlterarColaborador(new DadosColaborador { Cargo = "Analista" }, DadosPessoaValidos.Hoje),
        "RetirarColaborador" => pessoa.RetirarColaborador(),
        _ => throw new ArgumentOutOfRangeException(nameof(operacao)),
    };
}
