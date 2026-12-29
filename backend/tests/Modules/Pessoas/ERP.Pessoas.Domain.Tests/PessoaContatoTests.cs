using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaContatoTests
{
    // E-mail (RN-07).

    [Theory]
    [Trait("CA", "CA-65")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Email_nao_informado_ou_so_com_espacos_e_recusado(string? email) =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Email = email },
            "Pessoa.Email.Obrigatorio", "O e-mail é obrigatório.", "Email");

    [Theory]
    [Trait("CA", "CA-29")]
    [Trait("CA", "CA-132")]
    [InlineData(" ana@empresa.com ", "ana@empresa.com")]
    [InlineData(" Ana@Empresa.com ", "Ana@Empresa.com")]
    public void Email_e_guardado_normalizado_e_como_informado(string email, string esperado) =>
        Assert.Equal(esperado, Cadastrar(DadosPessoaValidos.Criar() with { Email = email }).Email);

    [Fact]
    [Trait("CA", "CA-30")]
    public void Email_com_80_caracteres_e_aceito()
    {
        string email = EmailCom(80);
        Assert.Equal(email, Cadastrar(DadosPessoaValidos.Criar() with { Email = email }).Email);
    }

    [Fact]
    [Trait("CA", "CA-31")]
    public void Email_com_81_caracteres_e_recusado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Email = EmailCom(81) },
            "Pessoa.Email.TamanhoMaximo", "O e-mail tem no máximo 80 caracteres.", "Email");

    [Fact]
    [Trait("CA", "CA-495")]
    public void Email_com_pontos_antes_e_depois_do_arroba_e_aceito() =>
        Assert.Equal(
            "ana.silva@empresa.com.br",
            Cadastrar(DadosPessoaValidos.Criar() with { Email = "ana.silva@empresa.com.br" }).Email);

    [Theory]
    [Trait("CA", "CA-40")]
    [Trait("CA", "CA-496")]
    [Trait("CA", "CA-497")]
    [Trait("CA", "CA-498")]
    [Trait("CA", "CA-499")]
    [Trait("CA", "CA-500")]
    [Trait("CA", "CA-501")]
    [InlineData("ana@")]
    [InlineData("ana.empresa.com")]
    [InlineData("ana@x@empresa.com")]
    [InlineData("@empresa.com")]
    [InlineData("ana@empresa")]
    [InlineData("ana@.empresa.com")]
    [InlineData("ana@empresa.com.")]
    [InlineData("ana silva@empresa.com")]
    [InlineData("ana\tsilva@empresa.com")]
    [InlineData("ana silva@empresa.com")]
    public void Email_fora_do_formato_e_recusado(string email) =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Email = email },
            "Pessoa.Email.FormatoInvalido", "O e-mail não está num formato válido.", "Email");

    [Fact]
    public void Email_longo_e_fora_do_formato_traz_so_o_erro_de_tamanho() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Email = new string('a', 81) },
            "Pessoa.Email.TamanhoMaximo", "O e-mail tem no máximo 80 caracteres.", "Email");

    // Celular e telefone (RN-07).

    [Fact]
    [Trait("CA", "CA-27")]
    public void Celular_e_telefone_nao_informados_ficam_como_nao_informados()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Assert.Null(pessoa.Celular);
        Assert.Null(pessoa.Telefone);
    }

    [Theory]
    [Trait("CA", "CA-28")]
    [Trait("CA", "CA-502")]
    [InlineData("   ")]
    [InlineData("( ) -")]
    public void Celular_e_telefone_vazios_depois_da_normalizacao_ou_da_mascara_ficam_como_nao_informados(string valor)
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Celular = valor, Telefone = valor });

        Assert.Null(pessoa.Celular);
        Assert.Null(pessoa.Telefone);
    }

    [Theory]
    [Trait("CA", "CA-32")]
    [Trait("CA", "CA-70")]
    [Trait("CA", "CA-459")]
    [Trait("CA", "CA-460")]
    [InlineData("(98) 99999-1234")]
    [InlineData(" (98) 99999-1234 ")]
    [InlineData("(98)  99999-1234")]
    public void Celular_com_15_caracteres_depois_da_normalizacao_e_guardado_sem_mascara(string celular) =>
        Assert.Equal("98999991234", Cadastrar(DadosPessoaValidos.Criar() with { Celular = celular }).Celular);

    [Fact]
    [Trait("CA", "CA-33")]
    public void Celular_com_16_caracteres_e_recusado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Celular = "(98) 99999-12345" },
            "Pessoa.Celular.TamanhoMaximo", "O celular tem no máximo 15 caracteres.", "Celular");

    [Theory]
    [Trait("CA", "CA-41")]
    [Trait("CA", "CA-461")]
    [InlineData("11111111111111111111")]
    [InlineData(" 11111111111111111111 ")]
    public void Telefone_com_20_caracteres_depois_da_normalizacao_e_aceito(string telefone) =>
        Assert.Equal(
            "11111111111111111111",
            Cadastrar(DadosPessoaValidos.Criar() with { Telefone = telefone }).Telefone);

    [Fact]
    [Trait("CA", "CA-42")]
    public void Telefone_com_21_caracteres_e_recusado() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Telefone = new string('1', 21) },
            "Pessoa.Telefone.TamanhoMaximo", "O telefone tem no máximo 20 caracteres.", "Telefone");

    [Theory]
    [InlineData("(98) 3333-4444")]
    [InlineData("98.3333.4444")]
    public void Telefone_e_guardado_sem_mascara(string telefone) =>
        Assert.Equal("9833334444", Cadastrar(DadosPessoaValidos.Criar() with { Telefone = telefone }).Telefone);

    // Ordem dos erros entre campos.

    [Fact]
    public void Erro_do_contato_vem_antes_do_erro_do_documento()
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(
            DadosPessoaValidos.Criar() with { Email = null, Documento = "123" },
            DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        Assert.Equal(
            [
                new Error("Pessoa.Email.Obrigatorio", "O e-mail é obrigatório.", field: "Email"),
                new Error("Documento.QuantidadeDeDigitos", "O CPF deve ter 11 dígitos.", field: "Documento"),
            ],
            resultado.Errors);
    }

    // "@empresa.com" tem 12 caracteres; o restante é a parte antes do "@".
    private static string EmailCom(int tamanho) => new string('a', tamanho - 12) + "@empresa.com";
}
