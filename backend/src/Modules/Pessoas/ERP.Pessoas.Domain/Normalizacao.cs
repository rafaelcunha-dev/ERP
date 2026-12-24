using System.Text;

namespace ERP.Pessoas.Domain;

/// <summary>Tratamento dos textos da pessoa: a normalização da RN-02, a remoção da máscara dos telefones (RN-07 e RN-23) e, onde os requisitos pedem, só a remoção dos espaços das pontas (RN-17, RN-18, RN-19 e RN-21).</summary>
internal static class Normalizacao
{
    // Parênteses, hífen, pontos e espaços da máscara do telefone.
    private const string CaracteresDaMascaraTelefone = "()-. ";

    /// <summary>Tira os espaços (só U+0020) das pontas e junta os repetidos do meio.</summary>
    public static string AjustarEspacos(string texto)
    {
        return string.Join(' ', texto.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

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

    /// <summary>Tira só os espaços (só U+0020) das pontas, mantendo os do meio, e devolve null quando o texto fica vazio, ou seja, não informado.</summary>
    public static string? TirarEspacosDasPontas(string? texto)
    {
        if (texto is null)
        {
            return null;
        }

        string semEspacosNasPontas = texto.Trim(' ');
        return semEspacosNasPontas.Length == 0 ? null : semEspacosNasPontas;
    }

    /// <summary>Tira a máscara do telefone (parênteses, hífen, pontos e espaços) e devolve null quando o texto fica vazio, ou seja, não informado (RN-07).</summary>
    public static string? TirarMascaraTelefone(string? texto)
    {
        if (texto is null)
        {
            return null;
        }

        string semMascara = TirarCaracteres(texto, CaracteresDaMascaraTelefone);
        return semMascara.Length == 0 ? null : semMascara;
    }

    /// <summary>Tira do texto cada um dos caracteres informados.</summary>
    public static string TirarCaracteres(string texto, string caracteres)
    {
        var resultado = new StringBuilder();
        foreach (char caractere in texto)
        {
            if (!caracteres.Contains(caractere))
            {
                resultado.Append(caractere);
            }
        }

        return resultado.ToString();
    }
}
