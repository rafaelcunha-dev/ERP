namespace ERP.BuildingBlocks.Application;

/// <summary>Empresa (tenant) da operação atual, lida da identidade autenticada (ADR 0003, seção 2.2). Implementada na Api; usada só pela Infrastructure.</summary>
public interface ITenantContext
{
    /// <summary>Empresa da operação atual, ou null quando não há empresa. A falta de empresa é tratada como erro pelo ERP.BuildingBlocks.Infrastructure.</summary>
    Guid? TenantId { get; }
}
