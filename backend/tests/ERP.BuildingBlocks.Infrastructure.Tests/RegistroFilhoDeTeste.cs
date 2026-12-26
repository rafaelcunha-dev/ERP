using ERP.SharedKernel;

namespace ERP.BuildingBlocks.Infrastructure.Tests;

/// <summary>Entidade filha com dono, usada só pelo ContextoDeTeste para comprovar a chave estrangeira composta (ADR 0003, seções 3.4 e 3.6).</summary>
public sealed class RegistroFilhoDeTeste : Entity, ITenantOwned
{
    public Guid RegistroId { get; set; }

    public string Descricao { get; set; } = string.Empty;
}
