namespace ERP.Pessoas.Application;

/// <summary>Data atual no horário de Brasília (RN-06), calculada pela Application e entregue ao domínio.</summary>
internal static class HorarioDeBrasilia
{
    // Nome IANA, aceito no Windows e no Linux; o fuso segue as regras oficiais, inclusive uma volta do horário de verão.
    private static readonly TimeZoneInfo _fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public static DateOnly DataAtual(TimeProvider relogio) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(relogio.GetUtcNow(), _fuso).DateTime);
}
