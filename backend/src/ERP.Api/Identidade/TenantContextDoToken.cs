using ERP.BuildingBlocks.Application;

namespace ERP.Api.Identidade;

/// <summary>
/// ITenantContext da Api (ADR 0002, seção 6; ADR 0003, seção 2.2; D13 da atividade 5.7): a empresa do token da requisição
/// atual, lida a cada uso, com a regra da política padrão (EmpresaDoToken). Fora de uma requisição, ou sem empresa válida, null.
/// </summary>
internal sealed class TenantContextDoToken(IHttpContextAccessor httpContextAccessor) : ITenantContext
{
    public Guid? TenantId =>
        httpContextAccessor.HttpContext?.User is { } usuario ? EmpresaDoToken.Ler(usuario) : null;
}
