using ERP.Identidade.Domain;

namespace ERP.Identidade.Application;

/// <summary>Escrita e busca da sessão (ADR 0002, seção 4); a busca pelo hash do token de renovação chega com a renovação (D1, item 5).</summary>
public interface ISessaoRepository
{
    /// <summary>Inclui a sessão aberta, gravada no próximo <see cref="IUnitOfWork.SaveChangesAsync"/>.</summary>
    void Adicionar(Sessao sessao);
}
