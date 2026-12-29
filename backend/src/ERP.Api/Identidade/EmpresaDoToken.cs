using System.Security.Claims;
using ERP.Identidade.Application;

namespace ERP.Api.Identidade;

/// <summary>A empresa do token (ADR 0003, seção 2.2; D11 da atividade 5.7): exatamente um claim tenant_id, com um Guid diferente de Guid.Empty.</summary>
/// <remarks>Usada pela política padrão e pelo ITenantContext (item 5 da atividade 5.7): uma regra só, nos dois lugares.</remarks>
internal static class EmpresaDoToken
{
    /// <summary>A empresa da identidade, ou null quando o claim falta, se repete ou não é um Guid válido.</summary>
    public static Guid? Ler(ClaimsPrincipal usuario)
    {
        ArgumentNullException.ThrowIfNull(usuario);

        Claim[] claims = [.. usuario.FindAll(ClaimsDoToken.Empresa)];
        return claims.Length == 1 && Guid.TryParse(claims[0].Value, out Guid empresa) && empresa != Guid.Empty
            ? empresa
            : null;
    }
}
