using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using ERP.SharedKernel;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Identidade;

/// <summary>Recusa do Result em ProblemDetails (D20 da atividade 5.6): o código HTTP vem do primeiro erro, e a lista traz todos.</summary>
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

    // Um erro sem código HTTP é erro de programação: a exceção vira 500.
    private static int Status(Error erro)
    {
        if (erro == ErrosDeAcesso.EmailObrigatorio || erro == ErrosDeAcesso.SenhaObrigatoria)
        {
            return StatusCodes.Status400BadRequest;
        }

        if (erro == ErrosDeAcesso.CredenciaisInvalidas || erro == Sessao.ErroEncerrada)
        {
            return StatusCodes.Status401Unauthorized;
        }

        if (erro == ErrosDeAcesso.EmpresaSuspensa || erro == ErrosDeAcesso.EmpresaCancelada || erro == ErrosDeAcesso.UsuarioBloqueado)
        {
            return StatusCodes.Status403Forbidden;
        }

        throw new InvalidOperationException($"O erro {erro.Code} não tem código HTTP definido.");
    }
}
