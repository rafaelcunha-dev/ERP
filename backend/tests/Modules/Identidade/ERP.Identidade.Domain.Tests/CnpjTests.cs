using ERP.SharedKernel;

namespace ERP.Identidade.Domain.Tests;

public class CnpjTests
{
    // Aceito: guardado sem a máscara, depois da normalização da RN-02 (RN-ID-01).

    [Fact]
    [Trait("CA", "CA-ID-01")]
    public void Cnpj_com_mascara_e_guardado_sem_a_mascara() =>
        AssertAceito(Cnpj.Criar("12.345.678/0001-95"), "12345678000195");

    [Fact]
    [Trait("CA", "CA-ID-07")]
    public void Cnpj_com_espacos_nas_pontas_e_aceito_e_guardado_sem_eles() =>
        AssertAceito(Cnpj.Criar(" 12.345.678/0001-95 "), "12345678000195");

    [Fact]
    [Trait("CA", "CA-ID-08")]
    public void Cnpj_com_digitos_verificadores_que_nao_conferem_e_aceito() =>
        AssertAceito(Cnpj.Criar("12.345.678/0001-90"), "12345678000190");

    // Recusado, na ordem da RN-ID-01: obrigatório, somente números, dígitos e tamanho.

    [Theory]
    [Trait("CA", "CA-ID-02")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("./-")]
    public void Cnpj_nao_informado_e_recusado(string? texto) =>
        AssertRecusado(Cnpj.Criar(texto), "Cnpj.Obrigatorio", "O CNPJ é obrigatório.");

    [Fact]
    [Trait("CA", "CA-ID-05")]
    public void Cnpj_com_letras_e_recusado() =>
        AssertRecusado(Cnpj.Criar("12.ABC.345/01DE-35"), "Cnpj.SomenteNumeros", "O CNPJ deve conter somente números.");

    [Theory]
    [Trait("CA", "CA-ID-03")]
    [Trait("CA", "CA-ID-04")]
    [InlineData("12.345.678/0001-9")]
    [InlineData("123456780001951")]
    public void Cnpj_sem_14_digitos_e_recusado(string texto) =>
        AssertRecusado(Cnpj.Criar(texto), "Cnpj.QuantidadeDeDigitos", "O CNPJ deve ter 14 dígitos.");

    [Fact]
    [Trait("CA", "CA-ID-06")]
    public void Cnpj_com_mais_de_18_caracteres_e_recusado() =>
        AssertRecusado(Cnpj.Criar("12..345.678/0001-95"), "Cnpj.TamanhoMaximo", "O CNPJ tem no máximo 18 caracteres.");

    private static void AssertAceito(Result<Cnpj> resultado, string numero)
    {
        Assert.True(resultado.IsSuccess);
        Assert.Equal(numero, resultado.Value.Numero);
    }

    private static void AssertRecusado(Result<Cnpj> resultado, string codigo, string mensagem)
    {
        Assert.True(resultado.IsFailure);
        Assert.Equal([new Error(codigo, mensagem)], resultado.Errors);
    }
}
