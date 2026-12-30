using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaTrocaDeTipoTests
{
    // Troca de tipo (RN-24): passam a valer as regras do novo tipo; papéis, endereços, contatos e campos de significado duplo são preservados.

    private static readonly DadosComunsPessoa _paraJuridica =
        DadosPessoaValidos.CriarComuns() with { Tipo = TipoPessoa.Juridica };

    private static readonly DadosComunsPessoa _paraFisica =
        DadosPessoaValidos.CriarComuns() with { Tipo = TipoPessoa.Fisica };

    [Fact]
    [Trait("CA", "CA-258")]
    public void Pessoa_fisica_passa_a_juridica_com_cnpj_valido()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Alterar(pessoa, _paraJuridica with { Documento = "12.345.678/0001-90" });

        Assert.Equal(TipoPessoa.Juridica, pessoa.Tipo);
        Assert.Equal("12345678000190", pessoa.Documento!.Numero);
    }

    [Fact]
    [Trait("CA", "CA-259")]
    public void Troca_para_juridica_com_cnpj_de_19_caracteres_e_recusada()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Result resultado = pessoa.Alterar(_paraJuridica with { Documento = "12..345.678/0001-90" }, DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        AssertRecusado(resultado, "Documento.TamanhoMaximo", "O CNPJ tem no máximo 18 caracteres.", "Documento");
        Assert.Equal(TipoPessoa.Fisica, pessoa.Tipo);
    }

    [Fact]
    [Trait("CA", "CA-260")]
    public void Troca_para_juridica_preserva_papel_endereco_e_contato()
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

        Alterar(pessoa, _paraJuridica);

        Assert.Same(cliente, pessoa.Cliente);
        Assert.Equal([endereco], pessoa.Enderecos);
        Assert.Equal([contato], pessoa.Contatos);
    }

    [Fact]
    [Trait("CA", "CA-261")]
    public void Troca_para_juridica_mantendo_o_cpf_e_recusada()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Documento = "123.456.789-09" });

        Result resultado = pessoa.Alterar(_paraJuridica with { Documento = "123.456.789-09" }, DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        AssertRecusado(resultado, "Documento.QuantidadeDeDigitos", "O CNPJ deve ter 14 dígitos.", "Documento");
        Assert.Equal(TipoPessoa.Fisica, pessoa.Tipo);
    }

    [Fact]
    [Trait("CA", "CA-262")]
    public void Pessoa_juridica_passa_a_fisica_com_cpf_valido()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Tipo = TipoPessoa.Juridica });

        Alterar(pessoa, _paraFisica with { Documento = "529.982.247-25" });

        Assert.Equal(TipoPessoa.Fisica, pessoa.Tipo);
        Assert.Equal("52998224725", pessoa.Documento!.Numero);
    }

    [Fact]
    [Trait("CA", "CA-263")]
    public void Troca_para_fisica_mantendo_o_cnpj_e_recusada_pela_quantidade_de_digitos()
    {
        Pessoa pessoa = Cadastrar(
            DadosPessoaValidos.Criar() with { Tipo = TipoPessoa.Juridica, Documento = "12.345.678/0001-90" });

        Result resultado = pessoa.Alterar(_paraFisica with { Documento = "12.345.678/0001-90" }, DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        AssertRecusado(resultado, "Documento.QuantidadeDeDigitos", "O CPF deve ter 11 dígitos.", "Documento");
        Assert.Equal(TipoPessoa.Juridica, pessoa.Tipo);
    }

    [Fact]
    [Trait("CA", "CA-264")]
    public void Troca_para_fisica_preserva_papel_endereco_e_contato()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            Tipo = TipoPessoa.Juridica,
            Fornecedor = new DadosFornecedor(),
            Enderecos = [DadosEnderecoValidos.Criar()],
            Contatos = [DadosContatoValidos.Criar()],
        });
        Fornecedor fornecedor = pessoa.Fornecedor!;
        Endereco endereco = pessoa.Enderecos[0];
        Contato contato = pessoa.Contatos[0];

        Alterar(pessoa, _paraFisica);

        Assert.Same(fornecedor, pessoa.Fornecedor);
        Assert.Equal([endereco], pessoa.Enderecos);
        Assert.Equal([contato], pessoa.Contatos);
    }

    [Fact]
    [Trait("CA", "CA-271")]
    public void Pessoa_fisica_sem_documento_passa_a_juridica_sem_documento()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Alterar(pessoa, _paraJuridica);

        Assert.Equal(TipoPessoa.Juridica, pessoa.Tipo);
        Assert.Null(pessoa.Documento);
    }

    [Fact]
    [Trait("CA", "CA-272")]
    public void Pessoa_juridica_sem_documento_passa_a_fisica_sem_documento()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Tipo = TipoPessoa.Juridica });

        Alterar(pessoa, _paraFisica);

        Assert.Equal(TipoPessoa.Fisica, pessoa.Tipo);
        Assert.Null(pessoa.Documento);
    }

    [Fact]
    [Trait("CA", "CA-273")]
    public void Troca_para_juridica_mantem_os_campos_de_significado_duplo()
    {
        var data = new DateOnly(1980, 5, 10);
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            RgInscricaoEstadual = "12.345.678-9",
            NomeFantasia = "Zé",
            DataNascimentoFundacao = data,
            IndicadorContribuinte = IndicadorContribuinte.NaoContribuinte,
            ConsumidorFinal = true,
        });

        Alterar(pessoa, _paraJuridica with
        {
            Documento = "12.345.678/0001-90",
            RgInscricaoEstadual = "12.345.678-9",
            NomeFantasia = "Zé",
            DataNascimentoFundacao = data,
            IndicadorContribuinte = IndicadorContribuinte.NaoContribuinte,
            ConsumidorFinal = true,
        });

        Assert.Equal(TipoPessoa.Juridica, pessoa.Tipo);
        Assert.Equal("12.345.678-9", pessoa.RgInscricaoEstadual);
        Assert.Equal("Zé", pessoa.NomeFantasia);
        Assert.Equal(data, pessoa.DataNascimentoFundacao);
        Assert.Equal(IndicadorContribuinte.NaoContribuinte, pessoa.IndicadorContribuinte);
        Assert.True(pessoa.ConsumidorFinal);
    }

    [Fact]
    [Trait("CA", "CA-274")]
    public void Troca_para_fisica_mantem_os_campos_de_significado_duplo_e_a_isencao()
    {
        var data = new DateOnly(2010, 2, 1);
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            Tipo = TipoPessoa.Juridica,
            IsentoInscricaoEstadual = true,
            NomeFantasia = "Mercadinho do Zé",
            DataNascimentoFundacao = data,
            IndicadorContribuinte = IndicadorContribuinte.ContribuinteIcms,
            ConsumidorFinal = false,
        });

        Alterar(pessoa, _paraFisica with
        {
            Documento = "529.982.247-25",
            IsentoInscricaoEstadual = true,
            NomeFantasia = "Mercadinho do Zé",
            DataNascimentoFundacao = data,
            IndicadorContribuinte = IndicadorContribuinte.ContribuinteIcms,
            ConsumidorFinal = false,
        });

        Assert.Equal(TipoPessoa.Fisica, pessoa.Tipo);
        Assert.True(pessoa.IsentoInscricaoEstadual);
        Assert.Equal("ISENTO", pessoa.RgInscricaoEstadual);
        Assert.Equal("Mercadinho do Zé", pessoa.NomeFantasia);
        Assert.Equal(data, pessoa.DataNascimentoFundacao);
        Assert.Equal(IndicadorContribuinte.ContribuinteIcms, pessoa.IndicadorContribuinte);
        Assert.False(pessoa.ConsumidorFinal);
    }
}
