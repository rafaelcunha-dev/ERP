using ERP.BuildingBlocks.Application;
using ERP.Identidade.Application;
using ERP.Pessoas.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Api.Tests;

/// <summary>
/// Endpoint só de teste (D8 da atividade 5.7), incluído na Api pela ApiDeTeste: passa pelo pipeline real e, sem atributo de
/// autorização, fica sob a política padrão (D10), que exige token e empresa. Devolve o usuário (sub) da identidade e, em
/// empresa, o que a requisição entrega ao acesso aos dados (CA-E05-13; D14).
/// </summary>
[ApiController]
[Route(Rota)]
public sealed class EndpointDeTeste : ControllerBase
{
    public const string Rota = "api/teste/identidade";

    /// <summary>
    /// O PessoasDbContext é internal: o teste o obtém pelo nome do tipo e o usa como DbContext, sem InternalsVisibleTo (D14).
    /// Um renome do tipo faz o GetType lançar exceção, e o teste falha.
    /// </summary>
    private const string TipoDoPessoasDbContext = "ERP.Pessoas.Infrastructure.Persistence.PessoasDbContext";

    [HttpGet]
    public ActionResult<string> Get() => User.FindFirst(ClaimsDoToken.Usuario)?.Value ?? string.Empty;

    [HttpGet("empresa")]
    public ActionResult<EmpresaDaRequisicao> GetEmpresa([FromServices] ITenantContext tenantContext)
    {
        Type tipo = typeof(ERP.Pessoas.Infrastructure.DependencyInjection).Assembly.GetType(TipoDoPessoasDbContext, throwOnError: true)!;
        DbContext contexto = (DbContext)HttpContext.RequestServices.GetRequiredService(tipo);

        return new EmpresaDaRequisicao(
            tenantContext.TenantId,
            contexto.Set<Pessoa>().ToQueryString(),
            contexto.GetService<IHistoryRepository>().GetCreateScript());
    }

    /// <summary>A empresa do ITenantContext, o SQL de Set&lt;Pessoa&gt;() com o filtro de empresa e o script do histórico das migrations.</summary>
    public sealed record EmpresaDaRequisicao(Guid? Empresa, string ConsultaDePessoas, string HistoricoDasMigrations);
}
