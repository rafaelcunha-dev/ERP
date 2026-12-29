using ERP.Identidade.Domain;

namespace ERP.Identidade.Application;

/// <summary>Escrita e busca da empresa (ADR 0002, seção 4), fora do isolamento por empresa (ADR 0005, seção 2).</summary>
public interface IEmpresaRepository
{
    /// <summary>Empresa pelo Id; null se não existe.</summary>
    Task<Empresa?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Empresa pelo CNPJ, em qualquer situação; null se não existe (RF-ID-04; D5 da atividade 5.8).</summary>
    /// <remarks>Serve à unicidade do cadastro, que conta também a empresa cancelada (CA-ID-10), e à identificação nas mudanças de situação.</remarks>
    Task<Empresa?> ObterPorCnpjAsync(Cnpj cnpj, CancellationToken cancellationToken);

    /// <summary>Inclui a empresa; ela só é gravada no SaveChangesAsync da unidade de trabalho.</summary>
    void Adicionar(Empresa empresa);
}
