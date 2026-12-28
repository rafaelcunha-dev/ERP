namespace ERP.Identidade.Domain;

/// <summary>Formato do e-mail da RN-07 dos requisitos do Cadastro de Pessoas, usado no e-mail de login (RN-ID-05).</summary>
/// <remarks>Cópia do FormatoEmail do ERP.Pessoas.Domain, que a fronteira entre módulos impede de usar (D2 da atividade 5.4): uma mudança na RN-07 é feita nos dois.</remarks>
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
