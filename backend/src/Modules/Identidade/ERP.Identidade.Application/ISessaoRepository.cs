using ERP.Identidade.Domain;

namespace ERP.Identidade.Application;

/// <summary>Escrita e busca da sessão (ADR 0002, seção 4).</summary>
public interface ISessaoRepository
{
    /// <summary>Inclui a sessão aberta, gravada no próximo <see cref="IUnitOfWork.SaveChangesAsync"/>.</summary>
    void Adicionar(Sessao sessao);

    /// <summary>Sessão não encerrada e com menos de 12 horas em <paramref name="agora"/>, pelo hash vigente ou por um já trocado; null se não há (ponto da atividade 5.5).</summary>
    Task<Sessao?> ObterEmVigorPeloHashAsync(string hash, DateTimeOffset agora, CancellationToken cancellationToken);

    /// <summary>Sessões do usuário não encerradas e com menos de 12 horas em <paramref name="agora"/>; vazia se não há (RN-ID-17 e CA-ID-104; D8 da atividade 5.8).</summary>
    /// <remarks>As já encerradas ou vencidas não renovam mais e ficam como estão.</remarks>
    Task<IReadOnlyList<Sessao>> ListarEmVigorDoUsuarioAsync(Guid usuarioId, DateTimeOffset agora, CancellationToken cancellationToken);
}
