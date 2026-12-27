using ERP.SharedKernel;

namespace ERP.BuildingBlocks.Infrastructure.Tests;

/// <summary>Entidade mínima com dono e exclusão lógica, usada só pelo ContextoDeTeste.</summary>
public sealed class RegistroDeTeste : Entity, ITenantOwned, ISoftDeletable
{
    public string Nome { get; set; } = string.Empty;

    public bool Excluida { get; set; }

    public CodigoDeTeste? Codigo { get; set; }
}
