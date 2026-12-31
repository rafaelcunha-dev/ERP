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

    [Fact]
    public void Texto_mantem_maiusculas_e_acentos_porque_a_comparacao_e_do_banco()
    {
        TermoDeBusca termo = Criar("José Conceição");

        Assert.Equal("José Conceição", termo.Texto);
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

    private static TermoDeBusca Criar(string busca) =>
        TermoDeBusca.Criar(busca) ?? throw new InvalidOperationException("O termo deveria existir.");
}
