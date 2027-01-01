using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaPapeisTests
{
    // Regra geral dos papéis (RN-15).

    [Fact]
    [Trait("CA", "CA-80")]
    public void Cadastro_sem_papeis_e_aceito_e_a_pessoa_fica_sem_nenhum_papel()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Assert.Null(pessoa.Cliente);
        Assert.Null(pessoa.Fornecedor);
        Assert.Null(pessoa.Vendedor);
        Assert.Null(pessoa.Transportadora);
        Assert.Null(pessoa.Colaborador);
    }

    [Fact]
    [Trait("CA", "CA-81")]
    public void Pessoa_cadastrada_com_os_papeis_cliente_e_fornecedor_exerce_os_dois()
    {
        Pessoa pessoa = Cadastrar(
            DadosPessoaValidos.Criar() with { Cliente = new DadosCliente(), Fornecedor = new DadosFornecedor() });

        Assert.NotNull(pessoa.Cliente);
        Assert.NotNull(pessoa.Fornecedor);
    }

    // Ordem dos erros entre papéis.

    [Fact]
    public void Erros_dos_papeis_vem_na_ordem_dos_requisitos()
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(
            DadosPessoaValidos.Criar() with
            {
                Cliente = new DadosCliente { LimiteCredito = -1m },
                Fornecedor = new DadosFornecedor { PrazoEntregaDias = -1 },
                Vendedor = new DadosVendedor { ComissaoPadrao = -1m },
                Transportadora = new DadosTransportadora { ContatoResponsavel = new string('a', 101) },
                Colaborador = new DadosColaborador { Cargo = new string('a', 151) },
            },
            DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        Assert.Equal(
            [
                new Error("Cliente.LimiteCredito.ForaDoIntervalo", "O limite de crédito deve estar entre 0,00 e 9.999.999.999.999,99.", field: "Cliente.LimiteCredito"),
                new Error("Fornecedor.PrazoEntrega.ForaDoIntervalo", "O prazo de entrega deve estar entre 0 e 2.147.483.647 dias.", field: "Fornecedor.PrazoEntregaDias"),
                new Error("Vendedor.ComissaoPadrao.ForaDoIntervalo", "A comissão padrão deve estar entre 0,00 e 100,00.", field: "Vendedor.ComissaoPadrao"),
                new Error("Transportadora.ContatoResponsavel.TamanhoMaximo", "O contato responsável tem no máximo 100 caracteres.", field: "Transportadora.ContatoResponsavel"),
                new Error("Colaborador.Cargo.TamanhoMaximo", "O cargo tem no máximo 150 caracteres.", field: "Colaborador.Cargo"),
            ],
            resultado.Errors);
    }
}
