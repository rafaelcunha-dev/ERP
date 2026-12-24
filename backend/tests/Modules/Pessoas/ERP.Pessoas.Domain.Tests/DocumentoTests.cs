using ERP.SharedKernel;

namespace ERP.Pessoas.Domain.Tests;

public class DocumentoTests
{
    // EstaVazio: vazio depois de tirar a máscara conta como não informado (RN-14).

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("./-")]
    [InlineData(" . / - ")]
    public void EstaVazio_quando_nao_sobra_nada_depois_de_tirar_a_mascara(string? texto) =>
        Assert.True(Documento.EstaVazio(texto));

    [Theory]
    [InlineData("1")]
    [InlineData("A")]
    [InlineData("529.982.247-25")]
    public void Nao_esta_vazio_quando_sobra_algum_caractere(string texto) =>
        Assert.False(Documento.EstaVazio(texto));

    // CPF aceito.

    [Fact]
    [Trait("CA", "CA-59")]
    public void Cpf_com_mascara_e_guardado_sem_a_mascara() =>
        AssertAceito(Documento.CriarCpf("123.456.789-09"), "12345678909");

    [Fact]
    [Trait("CA", "CA-457")]
    public void Cpf_com_espacos_nas_pontas_e_aceito_e_guardado_sem_eles() =>
        AssertAceito(Documento.CriarCpf(" 529.982.247-25 "), "52998224725");

    [Fact]
    [Trait("CA", "CA-71")]
    public void Cpf_com_14_caracteres_e_aceito() =>
        AssertAceito(Documento.CriarCpf("529.982.247-25"), "52998224725");

    [Fact]
    [Trait("CA", "CA-278")]
    public void Cpf_com_digitos_verificadores_que_nao_conferem_e_aceito() =>
        AssertAceito(Documento.CriarCpf("123.456.789-00"), "12345678900");

    [Fact]
    public void Espacos_repetidos_no_meio_contam_como_um_so_no_tamanho() =>
        AssertAceito(Documento.CriarCpf("529.982.247  25"), "52998224725");

    // CPF recusado.

    [Fact]
    [Trait("CA", "CA-269")]
    public void Cpf_com_letra_e_recusado() =>
        AssertRecusado(
            Documento.CriarCpf("529.982.247-2A"),
            "Documento.SomenteNumeros", "O CPF deve conter somente números.");

    [Fact]
    public void Cpf_com_digito_de_outro_alfabeto_e_recusado() =>
        AssertRecusado(
            Documento.CriarCpf("529.982.247-2٥"), // ٥: "cinco" arábico-índico.
            "Documento.SomenteNumeros", "O CPF deve conter somente números.");

    [Fact]
    [Trait("CA", "CA-265")]
    public void Cpf_com_10_digitos_e_recusado() =>
        AssertRecusado(
            Documento.CriarCpf("529.982.247-2"),
            "Documento.QuantidadeDeDigitos", "O CPF deve ter 11 dígitos.");

    [Fact]
    [Trait("CA", "CA-266")]
    public void Cpf_com_12_digitos_e_recusado() =>
        AssertRecusado(
            Documento.CriarCpf("529982247255"),
            "Documento.QuantidadeDeDigitos", "O CPF deve ter 11 dígitos.");

    [Fact]
    [Trait("CA", "CA-72")]
    public void Cpf_com_15_caracteres_e_recusado() =>
        AssertRecusado(
            Documento.CriarCpf("529..982.247-25"),
            "Documento.TamanhoMaximo", "O CPF tem no máximo 14 caracteres.");

    [Fact]
    public void Recusa_traz_so_a_primeira_regra_violada() =>
        AssertRecusado(
            Documento.CriarCpf("529..982.247-2A"), // Viola somente números e tamanho.
            "Documento.SomenteNumeros", "O CPF deve conter somente números.");

    // CNPJ aceito.

    [Fact]
    [Trait("CA", "CA-73")]
    public void Cnpj_com_18_caracteres_e_aceito() =>
        AssertAceito(Documento.CriarCnpj("12.345.678/0001-90"), "12345678000190");

    [Fact]
    [Trait("CA", "CA-458")]
    public void Cnpj_com_espacos_nas_pontas_e_aceito_e_guardado_sem_eles() =>
        AssertAceito(Documento.CriarCnpj(" 12.345.678/0001-90 "), "12345678000190");

    // CNPJ recusado.

    [Fact]
    [Trait("CA", "CA-270")]
    public void Cnpj_alfanumerico_e_recusado() =>
        AssertRecusado(
            Documento.CriarCnpj("12.ABC.345/01DE-35"),
            "Documento.SomenteNumeros", "O CNPJ deve conter somente números.");

    [Fact]
    [Trait("CA", "CA-267")]
    public void Cnpj_com_13_digitos_e_recusado() =>
        AssertRecusado(
            Documento.CriarCnpj("12.345.678/0001-9"),
            "Documento.QuantidadeDeDigitos", "O CNPJ deve ter 14 dígitos.");

    [Fact]
    [Trait("CA", "CA-268")]
    public void Cnpj_com_15_digitos_e_recusado() =>
        AssertRecusado(
            Documento.CriarCnpj("123456780001901"),
            "Documento.QuantidadeDeDigitos", "O CNPJ deve ter 14 dígitos.");

    [Fact]
    [Trait("CA", "CA-74")]
    public void Cnpj_com_19_caracteres_e_recusado() =>
        AssertRecusado(
            Documento.CriarCnpj("12..345.678/0001-90"),
            "Documento.TamanhoMaximo", "O CNPJ tem no máximo 18 caracteres.");

    // Erros de programação e igualdade.

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("./-")]
    public void CriarCpf_com_texto_vazio_lanca_ArgumentException(string texto) =>
        Assert.Throws<ArgumentException>(() => Documento.CriarCpf(texto));

    [Fact]
    public void CriarCpf_com_nulo_lanca_ArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => Documento.CriarCpf(null!));

    [Fact]
    public void CriarCnpj_com_texto_vazio_lanca_ArgumentException() =>
        Assert.Throws<ArgumentException>(() => Documento.CriarCnpj("./-"));

    [Fact]
    public void Documentos_com_o_mesmo_numero_sao_iguais() =>
        Assert.Equal(
            Documento.CriarCpf("123.456.789-09").Value,
            Documento.CriarCpf("12345678909").Value);

    private static void AssertAceito(Result<Documento> resultado, string numero)
    {
        Assert.True(resultado.IsSuccess);
        Assert.Equal(numero, resultado.Value.Numero);
    }

    private static void AssertRecusado(Result<Documento> resultado, string codigo, string mensagem)
    {
        Assert.True(resultado.IsFailure);
        Assert.Equal([new Error(codigo, mensagem)], resultado.Errors);
    }
}
