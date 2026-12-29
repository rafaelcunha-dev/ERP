using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaDadosGeraisFiscaisTests
{
    // Observações (RN-09).

    [Fact]
    [Trait("CA", "CA-38")]
    public void Observacoes_nao_informadas_ficam_como_nao_informadas() =>
        Assert.Null(Cadastrar(DadosPessoaValidos.Criar()).Observacoes);

    [Fact]
    [Trait("CA", "CA-39")]
    public void Observacoes_sao_guardadas_como_digitadas()
    {
        const string observacoes = "  Cliente antigo.\n  Ligar  antes de visitar.  ";
        Assert.Equal(observacoes, Cadastrar(DadosPessoaValidos.Criar() with { Observacoes = observacoes }).Observacoes);
    }

    [Fact]
    [Trait("CA", "CA-467")]
    public void Observacoes_com_2000_caracteres_sao_aceitas()
    {
        string observacoes = new('a', 2000);
        Assert.Equal(observacoes, Cadastrar(DadosPessoaValidos.Criar() with { Observacoes = observacoes }).Observacoes);
    }

    [Theory]
    [Trait("CA", "CA-468")]
    [Trait("CA", "CA-469")]
    [InlineData(0, 2001, 0)]
    [InlineData(1, 1999, 1)]
    public void Observacoes_com_mais_de_2000_caracteres_como_digitadas_sao_recusadas(int espacosAntes, int letras, int espacosDepois) =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with
            {
                Observacoes = new string(' ', espacosAntes) + new string('a', letras) + new string(' ', espacosDepois),
            },
            "Pessoa.Observacoes.TamanhoMaximo", "As observações têm no máximo 2.000 caracteres.", "Observacoes");

    // Responsável (RN-13).

    [Theory]
    [Trait("CA", "CA-54")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Responsavel_nao_informado_ou_so_com_espacos_fica_como_nao_informado(string? valor) =>
        Assert.Null(Cadastrar(DadosPessoaValidos.Criar() with { Responsavel = valor }).Responsavel);

    [Fact]
    [Trait("CA", "CA-55")]
    public void Responsavel_e_guardado_normalizado() =>
        Assert.Equal(
            "Carlos Souza",
            Cadastrar(DadosPessoaValidos.Criar() with { Responsavel = " Carlos  Souza " }).Responsavel);

    [Fact]
    [Trait("CA", "CA-56")]
    public void Responsavel_com_80_caracteres_e_aceito()
    {
        string valor = new('a', 80);
        Assert.Equal(valor, Cadastrar(DadosPessoaValidos.Criar() with { Responsavel = valor }).Responsavel);
    }

    [Fact]
    [Trait("CA", "CA-57")]
    public void Responsavel_com_81_caracteres_e_recusado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Responsavel = new string('a', 81) },
            "Pessoa.Responsavel.TamanhoMaximo", "O responsável tem no máximo 80 caracteres.", "Responsavel");

    // Indicador de contribuinte (RN-10).

    [Fact]
    [Trait("CA", "CA-43")]
    public void Indicador_nao_informado_vem_como_nao_contribuinte() =>
        Assert.Equal(
            IndicadorContribuinte.NaoContribuinte,
            Cadastrar(DadosPessoaValidos.Criar()).IndicadorContribuinte);

    [Theory]
    [Trait("CA", "CA-44")]
    [InlineData(IndicadorContribuinte.ContribuinteIcms)]
    [InlineData(IndicadorContribuinte.ContribuinteIsento)]
    [InlineData(IndicadorContribuinte.NaoContribuinte)]
    public void Indicador_escolhido_e_guardado(IndicadorContribuinte indicador) =>
        Assert.Equal(
            indicador,
            Cadastrar(DadosPessoaValidos.Criar() with { IndicadorContribuinte = indicador }).IndicadorContribuinte);

    [Fact]
    [Trait("CA", "CA-503")]
    public void Indicador_fora_do_enum_e_recusado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { IndicadorContribuinte = (IndicadorContribuinte)99 },
            "Pessoa.IndicadorContribuinte.Invalido", "O indicador de contribuinte é inválido.", "IndicadorContribuinte");

    // Consumidor final (RN-11).

    [Fact]
    [Trait("CA", "CA-45")]
    public void Consumidor_final_nao_informado_vem_como_sim() =>
        Assert.True(Cadastrar(DadosPessoaValidos.Criar()).ConsumidorFinal);

    [Fact]
    [Trait("CA", "CA-46")]
    public void Consumidor_final_nao_e_guardado_como_revenda() =>
        Assert.False(Cadastrar(DadosPessoaValidos.Criar() with { ConsumidorFinal = false }).ConsumidorFinal);

    [Fact]
    public void Consumidor_final_sim_e_guardado() =>
        Assert.True(Cadastrar(DadosPessoaValidos.Criar() with { ConsumidorFinal = true }).ConsumidorFinal);

    // Demais dados fiscais (RN-12).

    [Fact]
    [Trait("CA", "CA-47")]
    public void Demais_dados_fiscais_nao_informados_ficam_como_nao_informados() =>
        AssertDemaisDadosFiscaisNaoInformados(Cadastrar(DadosPessoaValidos.Criar()));

    [Fact]
    [Trait("CA", "CA-48")]
    public void Demais_dados_fiscais_so_com_espacos_ficam_como_nao_informados() =>
        AssertDemaisDadosFiscaisNaoInformados(Cadastrar(DadosPessoaValidos.Criar() with
        {
            InscricaoMunicipal = "   ",
            InscricaoSuframa = "   ",
            EmailNotaFiscal = "   ",
            IdEstrangeiro = "   ",
        }));

    [Fact]
    [Trait("CA", "CA-49")]
    public void Inscricao_municipal_com_30_caracteres_e_aceita()
    {
        string valor = new('1', 30);
        Assert.Equal(valor, Cadastrar(DadosPessoaValidos.Criar() with { InscricaoMunicipal = valor }).InscricaoMunicipal);
    }

    [Fact]
    [Trait("CA", "CA-49")]
    public void Inscricao_municipal_com_31_caracteres_e_recusada() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { InscricaoMunicipal = new string('1', 31) },
            "Pessoa.InscricaoMunicipal.TamanhoMaximo", "A inscrição municipal tem no máximo 30 caracteres.", "InscricaoMunicipal");

    [Fact]
    [Trait("CA", "CA-50")]
    public void Inscricao_suframa_com_20_caracteres_e_aceita()
    {
        string valor = new('1', 20);
        Assert.Equal(valor, Cadastrar(DadosPessoaValidos.Criar() with { InscricaoSuframa = valor }).InscricaoSuframa);
    }

    [Fact]
    [Trait("CA", "CA-50")]
    public void Inscricao_suframa_com_21_caracteres_e_recusada() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { InscricaoSuframa = new string('1', 21) },
            "Pessoa.InscricaoSuframa.TamanhoMaximo", "A inscrição SUFRAMA tem no máximo 20 caracteres.", "InscricaoSuframa");

    [Fact]
    [Trait("CA", "CA-51")]
    public void Email_nota_fiscal_com_100_caracteres_e_aceito()
    {
        string email = EmailCom(100);
        Assert.Equal(email, Cadastrar(DadosPessoaValidos.Criar() with { EmailNotaFiscal = email }).EmailNotaFiscal);
    }

    [Fact]
    [Trait("CA", "CA-51")]
    public void Email_nota_fiscal_com_101_caracteres_e_recusado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { EmailNotaFiscal = EmailCom(101) },
            "Pessoa.EmailNotaFiscal.TamanhoMaximo", "O e-mail para o XML da nota fiscal tem no máximo 100 caracteres.", "EmailNotaFiscal");

    [Theory]
    [Trait("CA", "CA-52")]
    [InlineData("nfe@")]
    [InlineData("nfe.empresa.com")]
    [InlineData("nfe empresa@empresa.com")]
    public void Email_nota_fiscal_fora_do_formato_e_recusado(string email) =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { EmailNotaFiscal = email },
            "Pessoa.EmailNotaFiscal.FormatoInvalido", "O e-mail para o XML da nota fiscal não está num formato válido.", "EmailNotaFiscal");

    [Fact]
    public void Email_nota_fiscal_e_guardado_normalizado() =>
        Assert.Equal(
            "NFe@Empresa.com",
            Cadastrar(DadosPessoaValidos.Criar() with { EmailNotaFiscal = " NFe@Empresa.com " }).EmailNotaFiscal);

    [Fact]
    [Trait("CA", "CA-53")]
    public void Id_estrangeiro_com_20_caracteres_e_aceito()
    {
        string valor = new('A', 20);
        Assert.Equal(valor, Cadastrar(DadosPessoaValidos.Criar() with { IdEstrangeiro = valor }).IdEstrangeiro);
    }

    [Fact]
    [Trait("CA", "CA-53")]
    public void Id_estrangeiro_com_21_caracteres_e_recusado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { IdEstrangeiro = new string('A', 21) },
            "Pessoa.IdEstrangeiro.TamanhoMaximo", "O ID estrangeiro tem no máximo 20 caracteres.", "IdEstrangeiro");

    // Ordem dos erros entre campos.

    [Fact]
    public void Erros_dos_dados_gerais_e_fiscais_vem_na_ordem_dos_requisitos_antes_do_documento()
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(
            DadosPessoaValidos.Criar() with
            {
                Observacoes = new string('a', 2001),
                Responsavel = new string('a', 81),
                IndicadorContribuinte = (IndicadorContribuinte)99,
                IdEstrangeiro = new string('A', 21),
                Documento = "123",
            },
            DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        Assert.Equal(
            [
                new Error("Pessoa.Observacoes.TamanhoMaximo", "As observações têm no máximo 2.000 caracteres.", field: "Observacoes"),
                new Error("Pessoa.Responsavel.TamanhoMaximo", "O responsável tem no máximo 80 caracteres.", field: "Responsavel"),
                new Error("Pessoa.IndicadorContribuinte.Invalido", "O indicador de contribuinte é inválido.", field: "IndicadorContribuinte"),
                new Error("Pessoa.IdEstrangeiro.TamanhoMaximo", "O ID estrangeiro tem no máximo 20 caracteres.", field: "IdEstrangeiro"),
                new Error("Documento.QuantidadeDeDigitos", "O CPF deve ter 11 dígitos.", field: "Documento"),
            ],
            resultado.Errors);
    }

    private static void AssertDemaisDadosFiscaisNaoInformados(Pessoa pessoa)
    {
        Assert.Null(pessoa.InscricaoMunicipal);
        Assert.Null(pessoa.InscricaoSuframa);
        Assert.Null(pessoa.EmailNotaFiscal);
        Assert.Null(pessoa.IdEstrangeiro);
    }

    // "@empresa.com" tem 12 caracteres; o restante é a parte antes do "@".
    private static string EmailCom(int tamanho) => new string('a', tamanho - 12) + "@empresa.com";
}
