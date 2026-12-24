namespace ERP.SharedKernel;

/// <summary>Motivo de uma recusa: código estável, lido pelo programa, e mensagem, lida pelo usuário.</summary>
public sealed record Error
{
    public Error(string code, string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        Code = code;
        Message = message;
    }

    public string Code { get; }

    public string Message { get; }
}
