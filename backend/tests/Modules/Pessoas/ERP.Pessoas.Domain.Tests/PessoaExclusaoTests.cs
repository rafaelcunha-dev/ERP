using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaExclusaoTests
{
    // Exclusão lógica (RN-26) e exclusão definitiva (RN-28); a pessoa excluída não pode ser alterada (RN-24).

    [Fact]
    [Trait("CA", "CA-291")]
    public void Exclusao_marca_a_pessoa_como_excluida_e_preserva_os_dados()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Assert.True(pessoa.Excluir(possuiClientesVinculados: false).IsSuccess);

        Assert.True(pessoa.Excluida);
        Assert.Equal("Maria Silva", pessoa.Nome);
        Assert.Equal("maria@empresa.com", pessoa.Email);
    }

    [Fact]
    [Trait("CA", "CA-293")]
    public void Exclusao_preserva_papel_endereco_e_contato()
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

        Assert.Same(cliente, pessoa.Cliente);
        Assert.Equal([endereco], pessoa.Enderecos);
        Assert.Equal([contato], pessoa.Contatos);
    }

    [Fact]
    [Trait("CA", "CA-294")]
    public void Exclusao_de_pessoa_bloqueada_preserva_a_situacao()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Situacao = SituacaoPessoa.Bloqueada });

        Excluir(pessoa);

        Assert.True(pessoa.Excluida);
        Assert.Equal(SituacaoPessoa.Bloqueada, pessoa.Situacao);
    }

    [Fact]
    [Trait("CA", "CA-297")]
    public void Exclusao_de_pessoa_ja_excluida_e_recusada()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());
        Excluir(pessoa);

        AssertRecusado(
            pessoa.Excluir(possuiClientesVinculados: false),
            "Pessoa.Exclusao.JaExcluida", "A pessoa já está excluída.");
    }

    [Fact]
    [Trait("CA", "CA-353")]
    public void Exclusao_de_vendedor_com_clientes_vinculados_e_recusada()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Vendedor = new DadosVendedor() });

        AssertRecusado(
            pessoa.Excluir(possuiClientesVinculados: true),
            "Vendedor.ClientesVinculados",
            "O vendedor possui clientes vinculados; substitua ou remova o vendedor responsável desses clientes antes.");
        Assert.False(pessoa.Excluida);
    }

    [Fact]
    [Trait("CA", "CA-354")]
    [Trait("CA", "CA-361")]
    public void Exclusao_de_vendedor_sem_clientes_vinculados_em_atividade_e_aceita()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Vendedor = new DadosVendedor() });

        Excluir(pessoa);

        Assert.True(pessoa.Excluida);
    }

    [Theory]
    [Trait("CA", "CA-311")]
    [InlineData(SituacaoPessoa.Ativa)]
    [InlineData(SituacaoPessoa.Bloqueada)]
    public void Exclusao_definitiva_de_pessoa_nao_excluida_e_recusada(SituacaoPessoa situacao)
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Situacao = situacao });

        AssertRecusado(
            pessoa.VerificarExclusaoDefinitiva(),
            "Pessoa.ExclusaoDefinitiva.NaoExcluida", "A pessoa precisa ser excluída antes.");
    }

    [Fact]
    public void Exclusao_definitiva_de_pessoa_excluida_e_permitida()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());
        Excluir(pessoa);

        Assert.True(pessoa.VerificarExclusaoDefinitiva().IsSuccess);
    }

    [Fact]
    [Trait("CA", "CA-257")]
    public void Alteracao_de_pessoa_excluida_e_recusada()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());
        Excluir(pessoa);

        Result resultado = pessoa.Alterar(
            DadosPessoaValidos.CriarComuns() with { Nome = "Maria Souza" }, DadosPessoaValidos.Hoje);

        AssertRecusado(resultado, "Pessoa.Excluida", "A pessoa está excluída e precisa ser restaurada antes.");
        Assert.Equal("Maria Silva", pessoa.Nome);
    }

    [Theory]
    [InlineData("IncluirEndereco")]
    [InlineData("AlterarEndereco")]
    [InlineData("RemoverEndereco")]
    [InlineData("IncluirContato")]
    [InlineData("AlterarContato")]
    [InlineData("RemoverContato")]
    public void Operacao_de_endereco_ou_contato_em_pessoa_excluida_e_recusada(string operacao)
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            Enderecos = [DadosEnderecoValidos.Criar()],
            Contatos = [DadosContatoValidos.Criar()],
        });
        Endereco endereco = pessoa.Enderecos[0];
        Contato contato = pessoa.Contatos[0];
        Excluir(pessoa);

        Result resultado = operacao switch
        {
            "IncluirEndereco" => pessoa.IncluirEndereco(DadosEnderecoValidos.Criar()),
            "AlterarEndereco" => pessoa.AlterarEndereco(endereco.Id, DadosEnderecoValidos.Criar() with { Numero = "200" }),
            "RemoverEndereco" => pessoa.RemoverEndereco(endereco.Id),
            "IncluirContato" => pessoa.IncluirContato(DadosContatoValidos.Criar()),
            "AlterarContato" => pessoa.AlterarContato(contato.Id, DadosContatoValidos.Criar() with { Nome = "Ana Lima" }),
            "RemoverContato" => pessoa.RemoverContato(contato.Id),
            _ => throw new ArgumentOutOfRangeException(nameof(operacao)),
        };

        AssertRecusado(resultado, "Pessoa.Excluida", "A pessoa está excluída e precisa ser restaurada antes.");
        Assert.Equal([endereco], pessoa.Enderecos);
        Assert.Equal("100", endereco.Numero);
        Assert.Equal([contato], pessoa.Contatos);
        Assert.Equal("Carlos Silva", contato.Nome);
    }
}
