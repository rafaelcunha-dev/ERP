namespace ERP.Identidade.Application;

/// <summary>Nomes dos claims do token de acesso (D7 da atividade 5.6); a Api lê o da empresa para o ITenantContext.</summary>
public static class ClaimsDoToken
{
    /// <summary>O Id do usuário.</summary>
    public const string Usuario = "sub";

    /// <summary>O claim da empresa dos critérios: o Id da empresa do usuário, que é o TenantId dos módulos (ADR 0003, seção 2.2).</summary>
    public const string Empresa = "tenant_id";
}
