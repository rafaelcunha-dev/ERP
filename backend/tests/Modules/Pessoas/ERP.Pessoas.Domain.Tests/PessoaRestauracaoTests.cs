using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaRestauracaoTests
{
    // Restauração (RN-27): só da pessoa excluída; volta como estava, salvo o vínculo com um vendedor que não exerce mais o papel.

    private static readonly Guid _vendedorB = Guid.CreateVersion7();

    [Fact]
    [Trait("CA", "CA-298")]
    public void Restauracao_devolve_a_pessoa_com_situacao_papel_endereco_e_contato()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            Cliente = new DadosCliente(),
            Enderecos = [DadosEnderecoValidos.Criar()],
            Contatos = [DadosContatoValidos.Criar()],
        });
        Cliente cliente = pessoa.Cliente!;
        Endereco endereco = pessoa.Enderecos[0];
        Contato contato = pessoa.Contatos[0];
        Excluir(pessoa);

        Assert.True(pessoa.Restaurar(vendedorResponsavelExercePapel: true).IsSuccess);

        Assert.False(pessoa.Excluida);
        Assert.Equal(SituacaoPessoa.Ativa, pessoa.Situacao);
        Assert.Same(cliente, pessoa.Cliente);
        Assert.Equal([endereco], pessoa.Enderecos);
        Assert.Equal([contato], pessoa.Contatos);
    }

    [Fact]
    [Trait("CA", "CA-299")]
    public void Restauracao_de_pessoa_bloqueada_a_mantem_bloqueada()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Situacao = SituacaoPessoa.Bloqueada });
        Excluir(pessoa);

        Assert.True(pessoa.Restaurar(vendedorResponsavelExercePapel: true).IsSuccess);

        Assert.False(pessoa.Excluida);
        Assert.Equal(SituacaoPessoa.Bloqueada, pessoa.Situacao);
    }

    [Fact]
    [Trait("CA", "CA-300")]
    public void Restauracao_de_pessoa_nao_excluida_e_recusada()
    {
        Pessoa pessoa = ClienteDoVendedorB();

        AssertRecusado(
            pessoa.Restaurar(vendedorResponsavelExercePapel: false),
            "Pessoa.Restauracao.NaoExcluida", "A pessoa não está excluída.", campo: null);
        Assert.False(pessoa.Excluida);
        Assert.Equal(_vendedorB, pessoa.Cliente!.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-362")]
    public void Restauracao_desfaz_o_vinculo_com_vendedor_que_nao_exerce_mais_o_papel()
    {
        Pessoa pessoa = ClienteDoVendedorB();
        Excluir(pessoa);

        Assert.True(pessoa.Restaurar(vendedorResponsavelExercePapel: false).IsSuccess);

        Assert.False(pessoa.Excluida);
        Assert.NotNull(pessoa.Cliente);
        Assert.Null(pessoa.Cliente.VendedorResponsavelId);
    }

    [Fact]
    [Trait("CA", "CA-363")]
    [Trait("CA", "CA-366")]
    public void Restauracao_mantem_o_vinculo_com_vendedor_que_exerce_o_papel()
    {
        Pessoa pessoa = ClienteDoVendedorB();
        Excluir(pessoa);

        Assert.True(pessoa.Restaurar(vendedorResponsavelExercePapel: true).IsSuccess);

        Assert.False(pessoa.Excluida);
        Assert.Equal(_vendedorB, pessoa.Cliente!.VendedorResponsavelId);
    }

    private static Pessoa ClienteDoVendedorB() =>
        Cadastrar(DadosPessoaValidos.Criar() with
        {
            Cliente = new DadosCliente { VendedorResponsavelId = _vendedorB, VendedorResponsavelApto = true },
        });
}
