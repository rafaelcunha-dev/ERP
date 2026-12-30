using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaSituacaoTests
{
    // Situação da Pessoa (RN-25): ativa ou bloqueada, padrão ativa; independente da situação do vendedor.

    private static readonly DadosComunsPessoa _bloquear =
        DadosPessoaValidos.CriarComuns() with { Situacao = SituacaoPessoa.Bloqueada };

    private static readonly DadosComunsPessoa _ativar =
        DadosPessoaValidos.CriarComuns() with { Situacao = SituacaoPessoa.Ativa };

    [Fact]
    [Trait("CA", "CA-280")]
    public void Cadastro_sem_situacao_fica_ativo() =>
        Assert.Equal(SituacaoPessoa.Ativa, Cadastrar(DadosPessoaValidos.Criar()).Situacao);

    [Fact]
    [Trait("CA", "CA-281")]
    public void Cadastro_com_situacao_bloqueada_fica_bloqueado() =>
        Assert.Equal(
            SituacaoPessoa.Bloqueada,
            Cadastrar(DadosPessoaValidos.Criar() with { Situacao = SituacaoPessoa.Bloqueada }).Situacao);

    [Fact]
    [Trait("CA", "CA-282")]
    public void Pessoa_ativa_alterada_para_bloqueada_fica_bloqueada()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Alterar(pessoa, _bloquear);

        Assert.Equal(SituacaoPessoa.Bloqueada, pessoa.Situacao);
    }

    [Fact]
    [Trait("CA", "CA-283")]
    public void Pessoa_bloqueada_alterada_para_ativa_fica_ativa()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Situacao = SituacaoPessoa.Bloqueada });

        Alterar(pessoa, _ativar);

        Assert.Equal(SituacaoPessoa.Ativa, pessoa.Situacao);
    }

    [Fact]
    [Trait("CA", "CA-284")]
    public void Cadastro_com_situacao_fora_do_enum_e_recusado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Situacao = (SituacaoPessoa)99 },
            "Pessoa.Situacao.Invalida", "A situação é inválida.", "Situacao");

    [Fact]
    [Trait("CA", "CA-285")]
    public void Pessoa_bloqueada_com_o_telefone_alterado_continua_bloqueada()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Situacao = SituacaoPessoa.Bloqueada });

        Alterar(pessoa, _bloquear with { Telefone = "1133334444" });

        Assert.Equal("1133334444", pessoa.Telefone);
        Assert.Equal(SituacaoPessoa.Bloqueada, pessoa.Situacao);
    }

    [Fact]
    [Trait("CA", "CA-286")]
    public void Bloqueio_preserva_papel_endereco_e_contato()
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

        Alterar(pessoa, _bloquear);

        Assert.Same(cliente, pessoa.Cliente);
        Assert.Equal([endereco], pessoa.Enderecos);
        Assert.Equal([contato], pessoa.Contatos);
    }

    [Fact]
    [Trait("CA", "CA-290")]
    public void Alteracao_para_situacao_fora_do_enum_e_recusada_e_a_pessoa_continua_ativa()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Result resultado = pessoa.Alterar(
            DadosPessoaValidos.CriarComuns() with { Situacao = (SituacaoPessoa)99 }, DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        AssertRecusado(resultado, "Pessoa.Situacao.Invalida", "A situação é inválida.", "Situacao");
        Assert.Equal(SituacaoPessoa.Ativa, pessoa.Situacao);
    }

    [Fact]
    public void Alteracao_sem_situacao_vale_ativa_como_no_cadastro()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Situacao = SituacaoPessoa.Bloqueada });

        Alterar(pessoa, DadosPessoaValidos.CriarComuns());

        Assert.Equal(SituacaoPessoa.Ativa, pessoa.Situacao);
    }

    [Fact]
    [Trait("CA", "CA-332")]
    public void Bloqueio_da_pessoa_nao_altera_o_vendedor_ativo()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Vendedor = new DadosVendedor { Ativo = true } });

        Alterar(pessoa, _bloquear);

        Assert.Equal(SituacaoPessoa.Bloqueada, pessoa.Situacao);
        Assert.True(pessoa.Vendedor!.Ativo);
    }

    [Fact]
    [Trait("CA", "CA-333")]
    public void Desbloqueio_da_pessoa_nao_altera_o_vendedor_inativo()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            Situacao = SituacaoPessoa.Bloqueada,
            Vendedor = new DadosVendedor { Ativo = false },
        });

        Alterar(pessoa, _ativar);

        Assert.Equal(SituacaoPessoa.Ativa, pessoa.Situacao);
        Assert.False(pessoa.Vendedor!.Ativo);
    }
}
