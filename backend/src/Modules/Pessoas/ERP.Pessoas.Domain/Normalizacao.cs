using System.Globalization;
using System.Text;

namespace ERP.Pessoas.Domain;

/// <summary>Tratamento dos textos da pessoa: a normalização da RN-02, a remoção da máscara dos telefones (RN-07 e RN-23) e, onde os requisitos pedem, só a remoção dos espaços das pontas (RN-17, RN-18, RN-19 e RN-21).</summary>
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

    /// <summary>Tira só os espaços (só U+0020) das pontas, mantendo os do meio, e devolve null quando o texto fica vazio, ou seja, não informado.</summary>
    public static string? TirarEspacosDasPontas(string? texto)
    {
        string? semEspacosNasPontas = texto?.Trim(' ');
        return string.IsNullOrEmpty(semEspacosNasPontas) ? null : semEspacosNasPontas;
    }

    /// <summary>Tira a máscara do telefone (parênteses, hífen, pontos e espaços) e devolve null quando o texto fica vazio, ou seja, não informado (RN-07).</summary>
    public static string? TirarMascaraTelefone(string? texto)
    {
        if (texto is null)
        {
            return null;
        }

        string semMascara = string.Concat(texto.Where(c => c is not ('(' or ')' or '-' or '.' or ' ')));
        return semMascara.Length == 0 ? null : semMascara;
    }

    /// <summary>
    /// Texto comparado na busca (RF-06; D42 e D43 da atividade 6.10): caractere de controle vira espaço, letras em minúsculas e sem as
    /// marcas de acento, inclusive a cedilha. Os casos que a collation sem acento iguala e a decomposição não, como "ß" e "ss" ou "æ" e
    /// "ae", ficam de fora (D43).
    /// </summary>
    public static string ParaBusca(string texto)
    {
        ArgumentNullException.ThrowIfNull(texto);

        StringBuilder resultado = new(texto.Length);
        foreach (char caractere in texto.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
            {
                _ = resultado.Append(char.IsControl(caractere) ? ' ' : caractere);
            }
        }

        return resultado.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Nome e apelido para a busca, separados por "\n", que o <see cref="ParaBusca"/> não deixa no texto: nenhum termo atravessa os dois (D42).</summary>
    public static string TextoDeBusca(string nome, string? nomeFantasia) =>
        ParaBusca(nome) + "\n" + ParaBusca(nomeFantasia ?? string.Empty);
}
