using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Verificações compartilhadas pela Pessoa e pelos papéis: devolvem o erro, ou null quando o valor é aceito.</summary>
internal static class Verificacao
{
    private static readonly DateOnly _dataMinimaDoPapel = new DateOnly(1900, 1, 1);

    /// <summary>Recusa o texto acima do tamanho máximo; texto não informado (null) é aceito.</summary>
    public static Error? TamanhoMaximo(string? valor, int maximo, string codigo, string mensagem)
    {
        return valor != null && valor.Length > maximo ? new Error(codigo, mensagem) : null;
    }

    /// <summary>Máximo técnico dos valores em reais (RN-16, RN-17, RN-18 e RN-20).</summary>
    public const decimal ValorMaximoEmReais = 9_999_999_999_999.99m;

    /// <summary>Recusa o valor fora da faixa de 0 até o máximo ou com mais de 2 casas decimais; valor não informado (null) é aceito.</summary>
    /// <remarks>As casas são verificadas pelo valor, e não pela escala: 1,500 vale o mesmo que 1,50 e é aceito.</remarks>
    public static Error? Valor(decimal? valor, decimal maximo, Error foraDoIntervalo, Error casasDecimais)
    {
        if (valor is null)
        {
            return null;
        }

        if (valor < 0m || valor > maximo)
        {
            return foraDoIntervalo;
        }

        if (valor != decimal.Round(valor.Value, 2))
        {
            return casasDecimais;
        }

        return null;
    }

    /// <summary>Recusa a data dos papéis fora da faixa de 01/01/1900 a 31/12 do ano seguinte ao da data atual (RN-18 e RN-20); data não informada (null) é aceita.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília, calculada por quem chama.</param>
    public static Error? DataDoPapel(DateOnly? data, DateOnly dataAtual, Error foraDoIntervalo)
    {
        if (data is null)
        {
            return null;
        }

        DateOnly dataMaxima = new DateOnly(dataAtual.Year + 1, 12, 31);
        return data < _dataMinimaDoPapel || data > dataMaxima ? foraDoIntervalo : null;
    }

    /// <summary>Indica se o texto tem só os dígitos de 0 a 9; texto vazio também é aceito, e quem chama confere o tamanho.</summary>
    public static bool ContemSoDigitos(string texto)
    {
        foreach (char caractere in texto)
        {
            if (!char.IsAsciiDigit(caractere))
            {
                return false;
            }
        }

        return true;
    }
}
