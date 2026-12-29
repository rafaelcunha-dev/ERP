namespace ERP.SharedKernel;

/// <summary>
/// Motivo de uma recusa: código estável, lido pelo programa; mensagem, lida pelo usuário; tipo,
/// que define o código HTTP; e, quando houver, o campo recusado (ADR 0006).
/// </summary>
public sealed record Error
{
    /// <exception cref="ArgumentException">Código ou mensagem vazios, ou campo informado vazio.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Tipo fora de <see cref="ErrorType"/>.</exception>
    public Error(string code, string message, ErrorType type = ErrorType.Validation, string? field = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de erro desconhecido.");
        }

        if (field is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(field);
        }

        Code = code;
        Message = message;
        Type = type;
        Field = field;
    }

    public string Code { get; }

    public string Message { get; }

    public ErrorType Type { get; }

    /// <summary>
    /// Caminho do valor recusado nos dados de entrada, como <c>Enderecos[1].Cep</c>; nulo quando o
    /// motivo não se refere a um campo.
    /// </summary>
    public string? Field { get; }

    /// <summary>
    /// O mesmo erro, dentro do item <paramref name="index"/> da lista <paramref name="collection"/>:
    /// o campo <c>Cep</c> passa a <c>Enderecos[1].Cep</c>; sem campo, o caminho é o do item.
    /// </summary>
    /// <exception cref="ArgumentException">Nome da lista vazio.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Posição negativa.</exception>
    public Error ForItem(string collection, int index)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(collection);
        ArgumentOutOfRangeException.ThrowIfNegative(index);

        string item = $"{collection}[{index}]";

        return new Error(Code, Message, Type, Field is null ? item : $"{item}.{Field}");
    }

    /// <summary>
    /// O mesmo erro, dentro do objeto <paramref name="property"/>: o campo <c>LimiteCredito</c>
    /// passa a <c>Cliente.LimiteCredito</c>; sem campo, o caminho é o do objeto.
    /// </summary>
    /// <exception cref="ArgumentException">Nome do objeto vazio.</exception>
    public Error ForProperty(string property)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(property);

        return new Error(Code, Message, Type, Field is null ? property : $"{property}.{Field}");
    }
}
