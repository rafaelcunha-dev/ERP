namespace ERP.Pessoas.Domain;

/// <summary>Termo da busca da listagem (RF-06): o texto normalizado pela RN-02, procurado no nome e no apelido, e o mesmo texto sem a máscara do documento (RN-14).</summary>
/// <remarks>Maiúsculas e acentos ficam como vieram: a comparação sem diferença entre eles é feita pela collation das colunas.</remarks>
public sealed record TermoDeBusca
{
    private TermoDeBusca(string texto, string? documento)
    {
        Texto = texto;
        Documento = documento;
    }

    /// <summary>O termo normalizado, procurado inteiro em qualquer parte do nome e do apelido.</summary>
    public string Texto { get; }

    /// <summary>O termo sem a máscara, procurado em qualquer parte do documento; null quando fica vazio, e o documento não entra na comparação.</summary>
    public string? Documento { get; }

    /// <summary>O termo da busca, ou null quando nada sobra depois da normalização, o que equivale a não buscar.</summary>
    public static TermoDeBusca? Criar(string? busca)
    {
        string? texto = Normalizacao.Normalizar(busca);
        if (texto is null)
        {
            return null;
        }

        string documento = ERP.Pessoas.Domain.Documento.TirarMascara(texto);
        return new TermoDeBusca(texto, documento.Length == 0 ? null : documento);
    }
}
