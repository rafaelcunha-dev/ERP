using ERP.Identidade.Application;
using ERP.Identidade.Application.Login;
using ERP.Identidade.Application.Renovacao;
using ERP.Identidade.Application.Saida;
using ERP.SharedKernel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ERP.Api.Identidade;

/// <summary>
/// Login, renovação e saída (RF-ID-01 a RF-ID-03), anônimos: chegam antes de existir um token (ADR 0005, seção 4). O token de
/// renovação vai e volta no corpo JSON (D19 da atividade 5.6), e as recusas saem em ProblemDetails (D20).
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/identidade")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, DocumentoOpenApi.TipoDaRecusa)] // Todas: leitura e HTTPS.
public sealed class SessoesController(
    FazerLoginHandler fazerLoginHandler,
    RenovarSessaoHandler renovarSessaoHandler,
    SairHandler sairHandler) : ControllerBase
{
    /// <summary>Até 10 tentativas por minuto para cada origem (RNF-ID-01).</summary>
    [HttpPost("login")]
    [EnableRateLimiting(LimiteDeLogin.Politica)]
    [ProducesResponseType<AcessoConcedidoDto>(StatusCodes.Status200OK, DocumentoOpenApi.TipoDoJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, DocumentoOpenApi.TipoDaRecusa)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, DocumentoOpenApi.TipoDaRecusa)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, DocumentoOpenApi.TipoDaRecusa)]
    public async Task<IActionResult> Login(FazerLoginCommand command, CancellationToken cancellationToken) =>
        Resposta(await fazerLoginHandler.ExecutarAsync(command, cancellationToken));

    [HttpPost("renovacao")]
    [ProducesResponseType<AcessoConcedidoDto>(StatusCodes.Status200OK, DocumentoOpenApi.TipoDoJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, DocumentoOpenApi.TipoDaRecusa)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, DocumentoOpenApi.TipoDaRecusa)]
    public async Task<IActionResult> Renovacao(RenovarSessaoCommand command, CancellationToken cancellationToken) =>
        Resposta(await renovarSessaoHandler.ExecutarAsync(command, cancellationToken));

    /// <summary>Sempre 204 (RF-ID-03).</summary>
    [HttpPost("saida")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Saida(SairCommand command, CancellationToken cancellationToken)
    {
        await sairHandler.ExecutarAsync(command, cancellationToken);
        return NoContent();
    }

    private IActionResult Resposta(Result<AcessoConcedidoDto> resultado) =>
        resultado.IsSuccess ? Ok(resultado.Value) : RespostasDeErro.Recusa(resultado.Errors);
}
