namespace ERP.Pessoas.Domain;

/// <summary>Formato do e-mail da RN-07, que vale também para o e-mail do XML da nota fiscal (RN-12).</summary>
internal static class FormatoEmail
{
    /// <summary>Indica se o e-mail, já normalizado, segue o formato da RN-07; qualquer caractere de espaço (espaço, tabulação, quebra de linha, espaço não separável) o torna inválido.</summary>
    public static bool EhValido(string email)
    {
        ArgumentNullException.ThrowIfNull(email);

        int arroba = email.IndexOf('@');
        if (arroba <= 0 || arroba != email.LastIndexOf('@') || email.Any(char.IsWhiteSpace))
        {
            return false;
        }

        string dominio = email[(arroba + 1)..];
        return dominio.Contains('.') && !dominio.StartsWith('.') && !dominio.EndsWith('.');
    }
}
