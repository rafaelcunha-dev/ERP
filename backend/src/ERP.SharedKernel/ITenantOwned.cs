namespace ERP.SharedKernel;

/// <summary>Marca uma entidade com dono: ela pertence a uma empresa (tenant). O TenantId fica fora da classe, como shadow property do EF Core (ADR 0003, seção 3.1).</summary>
public interface ITenantOwned
{
}
