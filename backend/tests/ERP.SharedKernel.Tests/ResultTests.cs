namespace ERP.SharedKernel.Tests;

public class ResultTests
{
    private static readonly Error _erro1 = new Error("Teste.Codigo1", "Mensagem 1.");
    private static readonly Error _erro2 = new Error("Teste.Codigo2", "Mensagem 2.");

    [Fact]
    public void Success_e_sucesso_sem_erros()
    {
        var resultado = Result.Success();

        Assert.True(resultado.IsSuccess);
        Assert.False(resultado.IsFailure);
        Assert.Empty(resultado.Errors);
    }

    [Fact]
    public void Failure_e_falha_com_os_erros_na_ordem_recebida()
    {
        var resultado = Result.Failure([_erro1, _erro2]);

        Assert.False(resultado.IsSuccess);
        Assert.True(resultado.IsFailure);
        Assert.Equal([_erro1, _erro2], resultado.Errors);
    }

    [Fact]
    public void Failure_sem_erros_lanca_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure([]));
    }

    [Fact]
    public void Failure_copia_a_lista_recebida()
    {
        List<Error> erros = [_erro1];
        var resultado = Result.Failure(erros);

        erros.Add(_erro2);

        Assert.Equal([_erro1], resultado.Errors);
    }

    [Fact]
    public void Failure_aceita_um_erro_so()
    {
        Assert.Equal([_erro1], Result.Failure(_erro1).Errors);
    }
}
