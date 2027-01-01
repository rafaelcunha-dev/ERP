namespace ERP.SharedKernel.Tests;

public class ErrorTests
{
    [Fact]
    public void Erros_com_o_mesmo_codigo_e_a_mesma_mensagem_sao_iguais() =>
        Assert.Equal(
            new Error("Teste.Codigo", "Mensagem."),
            new Error("Teste.Codigo", "Mensagem."));

    [Fact]
    public void Erros_com_codigos_diferentes_sao_diferentes() =>
        Assert.NotEqual(
            new Error("Teste.Codigo1", "Mensagem."),
            new Error("Teste.Codigo2", "Mensagem."));

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Code_vazio_lanca_ArgumentException(string code) =>
        Assert.ThrowsAny<ArgumentException>(() => new Error(code, "Mensagem."));

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Message_vazia_lanca_ArgumentException(string message) =>
        Assert.ThrowsAny<ArgumentException>(() => new Error("Teste.Codigo", message));

    [Fact]
    public void Erro_sem_tipo_e_sem_campo_e_de_validacao_e_sem_campo()
    {
        Error erro = new("Teste.Codigo", "Mensagem.");

        Assert.Equal(ErrorType.Validation, erro.Type);
        Assert.Null(erro.Field);
    }

    [Fact]
    public void Erro_guarda_o_tipo_e_o_campo_informados()
    {
        Error erro = new("Teste.Codigo", "Mensagem.", ErrorType.NotFound, "Cep");

        Assert.Equal(ErrorType.NotFound, erro.Type);
        Assert.Equal("Cep", erro.Field);
    }

    [Fact]
    public void Tipo_desconhecido_lanca_ArgumentOutOfRangeException() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Error("Teste.Codigo", "Mensagem.", (ErrorType)99));

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Campo_vazio_lanca_ArgumentException(string field) =>
        Assert.ThrowsAny<ArgumentException>(
            () => new Error("Teste.Codigo", "Mensagem.", ErrorType.Validation, field));

    [Fact]
    public void Erros_com_tipos_diferentes_sao_diferentes() =>
        Assert.NotEqual(
            new Error("Teste.Codigo", "Mensagem.", ErrorType.Validation),
            new Error("Teste.Codigo", "Mensagem.", ErrorType.Conflict));

    [Fact]
    public void Erros_com_campos_diferentes_sao_diferentes() =>
        Assert.NotEqual(
            new Error("Teste.Codigo", "Mensagem.", ErrorType.Validation, "Cep"),
            new Error("Teste.Codigo", "Mensagem.", ErrorType.Validation, "Email"));

    [Fact]
    public void ForItem_poe_o_campo_dentro_do_item_e_mantem_o_resto()
    {
        Error erro = new Error("Teste.Codigo", "Mensagem.", ErrorType.Validation, "Cep")
            .ForItem("Enderecos", 1);

        Assert.Equal(
            new Error("Teste.Codigo", "Mensagem.", ErrorType.Validation, "Enderecos[1].Cep"),
            erro);
    }

    [Fact]
    public void ForItem_sem_campo_usa_o_caminho_do_item() =>
        Assert.Equal(
            "Contatos[0]",
            new Error("Teste.Codigo", "Mensagem.").ForItem("Contatos", 0).Field);

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ForItem_com_lista_vazia_lanca_ArgumentException(string collection) =>
        Assert.ThrowsAny<ArgumentException>(
            () => new Error("Teste.Codigo", "Mensagem.").ForItem(collection, 0));

    [Fact]
    public void ForItem_com_posicao_negativa_lanca_ArgumentOutOfRangeException() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Error("Teste.Codigo", "Mensagem.").ForItem("Enderecos", -1));

    [Fact]
    public void ForProperty_poe_o_campo_dentro_do_objeto_e_mantem_o_resto()
    {
        Error erro = new Error("Teste.Codigo", "Mensagem.", ErrorType.Validation, "LimiteCredito")
            .ForProperty("Cliente");

        Assert.Equal(
            new Error("Teste.Codigo", "Mensagem.", ErrorType.Validation, "Cliente.LimiteCredito"),
            erro);
    }

    [Fact]
    public void ForProperty_sem_campo_usa_o_nome_do_objeto() =>
        Assert.Equal(
            "Documento",
            new Error("Teste.Codigo", "Mensagem.").ForProperty("Documento").Field);

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ForProperty_com_nome_vazio_lanca_ArgumentException(string property) =>
        Assert.ThrowsAny<ArgumentException>(
            () => new Error("Teste.Codigo", "Mensagem.", ErrorType.Validation, "LimiteCredito").ForProperty(property));
}
