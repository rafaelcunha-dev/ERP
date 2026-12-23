namespace ERP.Pessoas.Domain;

/// <summary>Normalização da RN-02, que vale para todos os textos da pessoa.</summary>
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
