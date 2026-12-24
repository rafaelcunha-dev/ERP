namespace ERP.SharedKernel;

/// <summary>Resultado de uma operação que produz um valor: sucesso, com o valor, ou falha, com os motivos da recusa.</summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T? value, IReadOnlyList<Error> errors) : base(errors)
    {
        _value = value;
    }

    /// <exception cref="InvalidOperationException">O resultado é uma falha e não tem valor.</exception>
    public T Value
    {
        get
        {
            if (IsFailure)
            {
                throw new InvalidOperationException("Uma falha não tem valor; consulte Errors.");
            }

            return _value!;
        }
    }

    /// <exception cref="ArgumentNullException">Valor nulo: um sucesso precisa de um valor.</exception>
    public static Result<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new Result<T>(value, []);
    }

    /// <exception cref="ArgumentException">Nenhum erro informado: uma falha precisa de ao menos um motivo.</exception>
    public static new Result<T> Failure(params IEnumerable<Error> errors)
    {
        return new Result<T>(default, CopiarErros(errors));
    }
}
