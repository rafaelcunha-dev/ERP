using System.Text.Json;
using System.Text.Json.Serialization;
using ERP.SharedKernel;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api;

/// <summary>
/// Conversão única das recusas em ProblemDetails, para todos os módulos (ADR 0006, seções 1, 2, 3 e 5): o código HTTP vem do tipo
/// do primeiro erro, o title é a primeira mensagem, e a extensão erros traz todos, com o campo quando houver.
/// </summary>
internal static class RespostasDeErro
{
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
        Extensions = { ["erros"] = erros.Select(e => new ErroDaResposta(e.Code, e.Message, Campo(e.Field))).ToArray() },
    };

    // NotFound e Conflict entram com o primeiro endpoint que os devolve; até lá, a exceção vira 500.
    private static int Status(Error erro) => erro.Type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        _ => throw new InvalidOperationException($"O tipo {erro.Type} do erro {erro.Code} ainda não tem código HTTP definido."),
    };

    // Enderecos[1].Cep → enderecos[1].cep: cada parte com a política de nomes da Api; a posição não muda (ADR 0006, seção 3).
    private static string? Campo(string? field) =>
        field is null ? null : string.Join('.', field.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));

    /// <summary>Item da extensão erros; o campo sai do JSON quando o motivo não se refere a um campo.</summary>
    private sealed record ErroDaResposta(
        string Codigo,
        string Mensagem,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Campo);
}
