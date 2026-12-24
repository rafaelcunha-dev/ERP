namespace ERP.SharedKernel.Tests;

public class ErrorTests
{
    [Fact]
    public void Erros_com_o_mesmo_codigo_e_a_mesma_mensagem_sao_iguais()
    {
        Assert.Equal(
            new Error("Teste.Codigo", "Mensagem."),
            new Error("Teste.Codigo", "Mensagem."));
    }

    [Fact]
    public void Erros_com_codigos_diferentes_sao_diferentes()
    {
        Assert.NotEqual(
            new Error("Teste.Codigo1", "Mensagem."),
            new Error("Teste.Codigo2", "Mensagem."));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Code_vazio_lanca_ArgumentException(string code)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Error(code, "Mensagem."));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Message_vazia_lanca_ArgumentException(string message)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Error("Teste.Codigo", message));
    }
}
