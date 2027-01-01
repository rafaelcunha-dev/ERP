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
/// renovação vai só no cookie, e a renovação e a saída exigem o cabeçalho próprio contra CSRF (ADR 0009, seções 2 e 3); as
/// recusas saem em ProblemDetails (D20 da atividade 5.6).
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
    private const string CookieDeRenovacao = "erp-renovacao";
    private const string CabecalhoDeSessao = "X-ERP-Sessao";

    // O mesmo Path na gravação e no apagamento: com outro, o navegador trataria como outro cookie e não o apagaria.
    private const string CaminhoDoCookie = "/api/identidade";

    /// <summary>Até 10 tentativas por minuto para cada origem (RNF-ID-01). Sem o cabeçalho próprio: não lê o cookie.</summary>
    [HttpPost("login")]
    [EnableRateLimiting(LimiteDeLogin.Politica)]
    [ProducesResponseType<AcessoConcedidoResponse>(StatusCodes.Status200OK, DocumentoOpenApi.TipoDoJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, DocumentoOpenApi.TipoDaRecusa)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, DocumentoOpenApi.TipoDaRecusa)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, DocumentoOpenApi.TipoDaRecusa)]
    public async Task<IActionResult> Login(FazerLoginCommand command, CancellationToken cancellationToken) =>
        Resposta(await fazerLoginHandler.ExecutarAsync(command, cancellationToken));

    /// <summary>Sem corpo: o token vem só do cookie, lido depois de conferido o cabeçalho próprio.</summary>
    [HttpPost("renovacao")]
    [ProducesResponseType<AcessoConcedidoResponse>(StatusCodes.Status200OK, DocumentoOpenApi.TipoDoJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, DocumentoOpenApi.TipoDaRecusa)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, DocumentoOpenApi.TipoDaRecusa)]
    public async Task<IActionResult> Renovacao(CancellationToken cancellationToken)
    {
        if (SemCabecalhoDeSessao())
        {
            return RespostasDeErro.Recusa([RespostasDeErro.CabecalhoDeSessaoAusente]);
        }

        RenovarSessaoCommand command = new(Request.Cookies[CookieDeRenovacao]);
        return Resposta(await renovarSessaoHandler.ExecutarAsync(command, cancellationToken));
    }

    /// <summary>Com o cabeçalho próprio, sempre 204 (RF-ID-03), e o cookie é apagado; sem o cookie, nada muda.</summary>
    [HttpPost("saida")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Saida(CancellationToken cancellationToken)
    {
        if (SemCabecalhoDeSessao())
        {
            return RespostasDeErro.Recusa([RespostasDeErro.CabecalhoDeSessaoAusente]);
        }

        await sairHandler.ExecutarAsync(new SairCommand(Request.Cookies[CookieDeRenovacao]), cancellationToken);
        Response.Cookies.Delete(CookieDeRenovacao, OpcoesDoCookie(expiraEm: null));
        return NoContent();
    }

    // Só a presença conta, com qualquer valor: outro site não consegue enviar um cabeçalho próprio (ADR 0009, seção 3).
    private bool SemCabecalhoDeSessao() => !Request.Headers.ContainsKey(CabecalhoDeSessao);

    // Aceito: o token de renovação vai só no cookie, com o prazo no fim da sessão, e o corpo não o traz. Recusado: o cookie
    // não muda, porque no 403 a sessão continua valendo.
    private IActionResult Resposta(Result<AcessoConcedidoDto> resultado)
    {
        if (!resultado.IsSuccess)
        {
            return RespostasDeErro.Recusa(resultado.Errors);
        }

        AcessoConcedidoDto acesso = resultado.Value;
        Response.Cookies.Append(CookieDeRenovacao, acesso.TokenDeRenovacao, OpcoesDoCookie(acesso.SessaoExpiraEm));
        return Ok(AcessoConcedidoResponse.De(acesso));
    }

    private static CookieOptions OpcoesDoCookie(DateTimeOffset? expiraEm) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = CaminhoDoCookie,
        Expires = expiraEm,
    };
}
