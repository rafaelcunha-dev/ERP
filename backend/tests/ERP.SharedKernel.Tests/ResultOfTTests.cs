namespace ERP.SharedKernel.Tests;

public class ResultOfTTests
{
    private static readonly Error _erro = new Error("Teste.Codigo", "Mensagem.");

    [Fact]
    public void Success_tem_o_valor_e_nao_tem_erros()
    {
        var resultado = Result<string>.Success("valor");

        Assert.True(resultado.IsSuccess);
        Assert.Equal("valor", resultado.Value);
        Assert.Empty(resultado.Errors);
    }

    [Fact]
    public void Failure_e_falha_com_os_erros()
    {
        var resultado = Result<string>.Failure(_erro);

        Assert.True(resultado.IsFailure);
        Assert.Equal([_erro], resultado.Errors);
    }

    [Fact]
    public void Value_de_uma_falha_lanca_InvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() => Result<string>.Failure(_erro).Value);
    }

    [Fact]
    public void Failure_sem_erros_lanca_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Result<string>.Failure([]));
    }

    [Fact]
    public void Success_com_valor_nulo_lanca_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Result<string>.Success(null!));
    }
}
