namespace ERP.Identidade.Domain;

/// <summary>Normalização da RN-02 dos requisitos do Cadastro de Pessoas, usada na razão social, no nome, no e-mail e no CNPJ (RN-ID-01, RN-ID-02, RN-ID-04 e RN-ID-05).</summary>
/// <remarks>Cópia de parte do Normalizacao do ERP.Pessoas.Domain, que a fronteira entre módulos impede de usar (D2 da atividade 5.4): uma mudança na RN-02 é feita nos dois.</remarks>
internal static class Normalizacao
{
    /// <summary>Tira os espaços (só U+0020) das pontas e junta os repetidos do meio.</summary>
    public static string AjustarEspacos(string texto) =>
        string.Join(' ', texto.Split(' ', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Ajusta os espaços e devolve null quando o texto fica vazio, ou seja, não informado.</summary>
    public static string? Normalizar(string? texto)
    {
        if (texto is null)
        {
            return null;
        }

        string normalizado = AjustarEspacos(texto);
        return normalizado.Length == 0 ? null : normalizado;
    }
}
