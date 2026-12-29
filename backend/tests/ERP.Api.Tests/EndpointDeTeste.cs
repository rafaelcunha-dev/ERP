using ERP.Identidade.Application;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Tests;

/// <summary>
/// Endpoint só de teste (D8 da atividade 5.7), incluído na Api pela ApiDeTeste: passa pelo pipeline real e, sem atributo de
/// autorização, fica sob a política padrão (D10), que exige token e empresa. Devolve o usuário (sub) da identidade; o item 5 o amplia.
/// </summary>
[ApiController]
[Route(Rota)]
public sealed class EndpointDeTeste : ControllerBase
{
    public const string Rota = "api/teste/identidade";

    [HttpGet]
    public ActionResult<string> Get() => User.FindFirst(ClaimsDoToken.Usuario)?.Value ?? string.Empty;
}
