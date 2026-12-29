using ERP.SharedKernel;

namespace ERP.Pessoas.Domain;

/// <summary>Verificações compartilhadas pela Pessoa e pelos papéis: devolvem o erro, ou null quando o valor é aceito.</summary>
internal static class Verificacao
{
    private static readonly DateOnly _dataMinimaDoPapel = new(1900, 1, 1);

    /// <summary>Recusa o texto acima do tamanho máximo; texto não informado (null) é aceito.</summary>
    /// <param name="campo">Nome do dado de entrada, gravado no erro.</param>
    public static Error? TamanhoMaximo(string? valor, int maximo, string campo, string codigo, string mensagem) =>
        valor?.Length > maximo ? new Error(codigo, mensagem, field: campo) : null;

    /// <summary>Máximo técnico dos valores em reais (RN-16, RN-17, RN-18 e RN-20).</summary>
    public const decimal ValorMaximoEmReais = 9_999_999_999_999.99m;

    /// <summary>Recusa o valor fora da faixa de 0 até o máximo ou com mais de 2 casas decimais; valor não informado (null) é aceito.</summary>
    /// <remarks>As casas são verificadas pelo valor, e não pela escala: 1,500 vale o mesmo que 1,50 e é aceito.</remarks>
    public static Error? Valor(decimal? valor, decimal maximo, Error foraDoIntervalo, Error casasDecimais) => valor switch
    {
        null => null,
        < 0m => foraDoIntervalo,
        { } v when v > maximo => foraDoIntervalo,
        { } v when v != decimal.Round(v, 2) => casasDecimais,
        _ => null,
    };

    /// <summary>Recusa a data dos papéis fora da faixa de 01/01/1900 a 31/12 do ano seguinte ao da data atual (RN-18 e RN-20); data não informada (null) é aceita.</summary>
    /// <param name="dataAtual">Data atual no horário de Brasília, calculada por quem chama.</param>
    public static Error? DataDoPapel(DateOnly? data, DateOnly dataAtual, Error foraDoIntervalo) =>
        data < _dataMinimaDoPapel || data > new DateOnly(dataAtual.Year + 1, 12, 31) ? foraDoIntervalo : null;
}
