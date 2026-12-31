using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaRestauracaoTests
{
    // Restauração (RN-27): só da pessoa excluída; volta como estava, salvo o vínculo com um vendedor que não exerce mais o papel.

    private static readonly Guid _vendedorB = Guid.CreateVersion7();

    private static readonly Error _emailJaCadastrado =
        new("Pessoa.Email.JaCadastrado", "O e-mail já pertence a outra pessoa.", field: "Email");

    private static readonly Error _cpfJaCadastrado =
        new("Pessoa.Documento.JaCadastrado", "O CPF já pertence a outra pessoa.", field: "Documento");

    private static readonly Error _codigoJaCadastrado = new(
        "Vendedor.Codigo.JaCadastrado", "O código de vendedor já pertence a outro vendedor.", field: "Vendedor.Codigo");

    // Unicidade na restauração (RN-27): o domínio informa os valores guardados e recusa os que a Application informar em uso.
    // Sem CA, como os demais testes da unicidade no domínio: os critérios são provados com as consultas (D1 da atividade 6.6).

    [Fact]
    public void Valores_para_restaurar_sao_o_email_o_documento_e_o_codigo_do_vendedor_exercido()
    {
        Pessoa pessoa = PessoaComValoresUnicos();
        Excluir(pessoa);

        Assert.Equal(new ValoresUnicos("ana@empresa.com", "12345678909", "V01"), pessoa.ValoresParaRestaurar());
    }

    [Fact]
    public void Valores_para_restaurar_nao_incluem_o_codigo_do_vendedor_retirado()
    {
        Pessoa pessoa = PessoaComValoresUnicos();
        Assert.True(pessoa.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess);
        Excluir(pessoa);

        Assert.Equal(new ValoresUnicos("ana@empresa.com", "12345678909", null), pessoa.ValoresParaRestaurar());
    }

    [Fact]
    public void Restauracao_com_o_email_em_uso_e_recusada_e_a_pessoa_continua_excluida()
    {
        Pessoa pessoa = PessoaComValoresUnicos();
        Excluir(pessoa);

        Result resultado = pessoa.Restaurar(new VerificacoesDoCadastro(true, false, false), vendedorResponsavelExercePapel: true);

        Assert.Equal([_emailJaCadastrado], resultado.Errors);
        Assert.True(pessoa.Excluida);
    }

    [Fact]
    public void Restauracao_com_o_documento_em_uso_e_recusada_e_a_pessoa_continua_excluida()
    {
        Pessoa pessoa = PessoaComValoresUnicos();
        Excluir(pessoa);

        Result resultado = pessoa.Restaurar(new VerificacoesDoCadastro(false, true, false), vendedorResponsavelExercePapel: true);

        Assert.Equal([_cpfJaCadastrado], resultado.Errors);
        Assert.True(pessoa.Excluida);
    }

    [Fact]
    public void Restauracao_com_o_codigo_de_vendedor_em_uso_e_recusada_e_a_pessoa_continua_excluida()
    {
        Pessoa pessoa = PessoaComValoresUnicos();
        Excluir(pessoa);

        Result resultado = pessoa.Restaurar(new VerificacoesDoCadastro(false, false, true), vendedorResponsavelExercePapel: true);

        Assert.Equal([_codigoJaCadastrado], resultado.Errors);
        Assert.True(pessoa.Excluida);
    }

    [Fact]
    public void Restauracao_com_email_e_documento_em_uso_traz_os_dois_motivos_nessa_ordem()
    {
        Pessoa pessoa = PessoaComValoresUnicos();
        Excluir(pessoa);

        Result resultado = pessoa.Restaurar(new VerificacoesDoCadastro(true, true, false), vendedorResponsavelExercePapel: true);

        Assert.Equal([_emailJaCadastrado, _cpfJaCadastrado], resultado.Errors);
        Assert.True(pessoa.Excluida);
    }

    [Fact]
    public void Restauracao_com_o_vendedor_retirado_ignora_o_codigo_em_uso()
    {
        Pessoa pessoa = PessoaComValoresUnicos();
        Assert.True(pessoa.RetirarVendedor(possuiOutrosClientesVinculados: false).IsSuccess);
        Excluir(pessoa);

        Assert.True(pessoa.Restaurar(new VerificacoesDoCadastro(false, false, true), vendedorResponsavelExercePapel: true).IsSuccess);

        Assert.False(pessoa.Excluida);
        Assert.True(pessoa.Vendedor!.Retirado);
        Assert.Equal("V01", pessoa.Vendedor.Codigo);
    }

    [Fact]
    public void Restauracao_recusada_pela_unicidade_mantem_o_vinculo_guardado_com_o_vendedor()
    {
        Pessoa pessoa = ClienteDoVendedorB();
        Excluir(pessoa);

        Result resultado = pessoa.Restaurar(new VerificacoesDoCadastro(true, false, false), vendedorResponsavelExercePapel: false);

        Assert.True(resultado.IsFailure);
        Assert.True(pessoa.Excluida);
        Assert.Equal(_vendedorB, pessoa.Cliente!.VendedorResponsavelId);
    }

    [Fact]
    public void Restauracao_de_pessoa_nao_excluida_com_valores_em_uso_traz_so_a_recusa_da_situacao() =>
        AssertRecusado(
            PessoaComValoresUnicos().Restaurar(new VerificacoesDoCadastro(true, true, true), vendedorResponsavelExercePapel: true),
            "Pessoa.Restauracao.NaoExcluida", "A pessoa não está excluída.", campo: null);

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

        Assert.True(pessoa.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: true).IsSuccess);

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

        Assert.True(pessoa.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: true).IsSuccess);

        Assert.False(pessoa.Excluida);
        Assert.Equal(SituacaoPessoa.Bloqueada, pessoa.Situacao);
    }

    [Fact]
    [Trait("CA", "CA-300")]
    public void Restauracao_de_pessoa_nao_excluida_e_recusada()
    {
        Pessoa pessoa = ClienteDoVendedorB();

        AssertRecusado(
            pessoa.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: false),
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

        Assert.True(pessoa.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: false).IsSuccess);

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

        Assert.True(pessoa.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: true).IsSuccess);

        Assert.False(pessoa.Excluida);
        Assert.Equal(_vendedorB, pessoa.Cliente!.VendedorResponsavelId);
    }

    private static Pessoa PessoaComValoresUnicos() =>
        Cadastrar(DadosPessoaValidos.Criar() with
        {
            Email = "ana@empresa.com",
            Documento = "123.456.789-09",
            Vendedor = new DadosVendedor { Codigo = "V01" },
        });

    private static Pessoa ClienteDoVendedorB() =>
        Cadastrar(DadosPessoaValidos.Criar() with
        {
            Cliente = new DadosCliente { VendedorResponsavelId = _vendedorB, VendedorResponsavelApto = true },
        });
}
