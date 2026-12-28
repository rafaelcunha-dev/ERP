using ERP.Identidade.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Tests;

/// <summary>
/// Endpoint só de teste (D8 da atividade 5.7), incluído na Api pela ApiDeTeste: passa pelo pipeline real, exige token e devolve o
/// usuário (sub) da identidade da requisição. Os itens 4 e 5 da atividade o ampliam.
/// </summary>
[ApiController]
[Authorize]
[Route(Rota)]
public sealed class EndpointDeTeste : ControllerBase
{
    public const string Rota = "api/teste/identidade";

    [HttpGet]
    public ActionResult<string> Get() => User.FindFirst(ClaimsDoToken.Usuario)?.Value ?? string.Empty;
}
