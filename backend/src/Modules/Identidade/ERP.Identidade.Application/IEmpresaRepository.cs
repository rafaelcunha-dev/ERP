using ERP.Identidade.Domain;

namespace ERP.Identidade.Application;

/// <summary>Escrita e busca da empresa (ADR 0002, seção 4), fora do isolamento por empresa (ADR 0005, seção 2).</summary>
public interface IEmpresaRepository
{
    /// <summary>Empresa pelo Id; null se não existe.</summary>
    Task<Empresa?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);
}
