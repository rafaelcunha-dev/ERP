namespace ERP.Pessoas.Domain.Tests;

public class TermoDeBuscaTests
{
    // Sem termo: a busca vazia depois da normalização equivale a não buscar (RF-06; CA-397).

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Sem_termo_quando_nada_sobra_depois_da_normalizacao(string? busca) =>
        Assert.Null(TermoDeBusca.Criar(busca));

    // Texto: a normalização da RN-02 (CA-396).

    [Fact]
    public void Texto_sem_os_espacos_das_pontas_e_com_os_do_meio_juntados()
    {
        TermoDeBusca termo = Criar("  maria   silva ");

        Assert.Equal("maria silva", termo.Texto);
    }

    // Texto para a busca: minúsculas, sem acento e sem cedilha, como o texto de busca da pessoa (D43 da atividade 6.10).

    [Fact]
    public void Texto_em_minusculas_sem_acentos_e_sem_cedilha()
    {
        TermoDeBusca termo = Criar("José CONCEIÇÃO");

        Assert.Equal("jose conceicao", termo.Texto);
    }

    [Fact]
    public void Caractere_de_controle_do_termo_vira_espaco()
    {
        TermoDeBusca termo = Criar("ana\ncomercio");

        Assert.Equal("ana comercio", termo.Texto);
    }

    // Documento: o termo sem a máscara do RN-14 (CA-398).

    [Theory]
    [InlineData("123.456.789-09", "12345678909")]
    [InlineData("12.345.678/0001-90", "12345678000190")]
    [InlineData(" 456 789 ", "456789")]
    public void Documento_e_o_termo_sem_a_mascara(string busca, string documento) =>
        Assert.Equal(documento, Criar(busca).Documento);

    // Só máscara: o texto continua, e o documento não entra na comparação (CA-400).

    [Fact]
    public void So_mascara_busca_o_texto_e_deixa_o_documento_de_fora()
    {
        TermoDeBusca termo = Criar(".-");

        Assert.Equal(".-", termo.Texto);
        Assert.Null(termo.Documento);
    }

    // Termo com letras: o documento guardado só tem dígitos (RN-14) e não entra na comparação (D36 da atividade 6.10).

    [Theory]
    [InlineData("silva")]
    [InlineData("123.456 a")]
    public void Termo_com_letras_deixa_o_documento_de_fora(string busca) =>
        Assert.Null(Criar(busca).Documento);

    private static TermoDeBusca Criar(string busca) =>
        TermoDeBusca.Criar(busca) ?? throw new InvalidOperationException("O termo deveria existir.");
}
