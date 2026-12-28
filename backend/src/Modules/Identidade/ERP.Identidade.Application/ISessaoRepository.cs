using ERP.Identidade.Domain;

namespace ERP.Identidade.Application;

/// <summary>Escrita e busca da sessão (ADR 0002, seção 4).</summary>
public interface ISessaoRepository
{
    /// <summary>Inclui a sessão aberta, gravada no próximo <see cref="IUnitOfWork.SaveChangesAsync"/>.</summary>
    void Adicionar(Sessao sessao);

    /// <summary>Sessão não encerrada e com menos de 12 horas em <paramref name="agora"/>, pelo hash vigente ou por um já trocado; null se não há (ponto da atividade 5.5).</summary>
    Task<Sessao?> ObterEmVigorPeloHashAsync(string hash, DateTimeOffset agora, CancellationToken cancellationToken);
}
