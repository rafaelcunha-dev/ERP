namespace ERP.SharedKernel;

/// <summary>Resultado de uma operação: sucesso, sem erros, ou falha, com os motivos da recusa.</summary>
public class Result
{
    private protected Result(IReadOnlyList<Error> errors)
    {
        Errors = errors;
    }

    public bool IsSuccess
    {
        get
        {
            return Errors.Count == 0;
        }
    }

    public bool IsFailure
    {
        get
        {
            return !IsSuccess;
        }
    }

    /// <summary>Motivos da recusa, na ordem recebida; vazia no sucesso.</summary>
    public IReadOnlyList<Error> Errors { get; }

    public static Result Success()
    {
        return new Result([]);
    }

    /// <exception cref="ArgumentException">Nenhum erro informado: uma falha precisa de ao menos um motivo.</exception>
    public static Result Failure(params IEnumerable<Error> errors)
    {
        return new Result(CopiarErros(errors));
    }

    private protected static Error[] CopiarErros(IEnumerable<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        Error[] copia = errors.ToArray();
        if (copia.Length == 0)
        {
            throw new ArgumentException("Uma falha precisa de ao menos um erro.", nameof(errors));
        }

        return copia;
    }
}
