using ERP.SharedKernel;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Identidade;

/// <summary>Recusa do Result em ProblemDetails: o código HTTP vem do tipo do primeiro erro (ADR 0006, seção 2), e a lista traz todos.</summary>
internal static class RespostasDeErro
{
    public static readonly Error LimiteDeTentativas =
        new("Login.LimiteDeTentativas", "Muitas tentativas. Aguarde um minuto e tente novamente.");

    public static ObjectResult Recusa(IReadOnlyList<Error> erros)
    {
        ArgumentNullException.ThrowIfNull(erros);

        ProblemDetails problema = Problema(Status(erros[0]), erros);
        return new ObjectResult(problema) { StatusCode = problema.Status, ContentTypes = { "application/problem+json" } };
    }

    public static ProblemDetails Problema(int status, IReadOnlyList<Error> erros) => new()
    {
        Status = status,
        Title = erros[0].Message,
        Extensions = { ["erros"] = erros.Select(e => new { codigo = e.Code, mensagem = e.Message }).ToArray() },
    };

    // NotFound e Conflict entram com o primeiro endpoint que os devolve; até lá, a exceção vira 500.
    private static int Status(Error erro) => erro.Type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        _ => throw new InvalidOperationException($"O tipo {erro.Type} do erro {erro.Code} ainda não tem código HTTP definido."),
    };
}
