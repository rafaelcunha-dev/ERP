namespace ERP.Pessoas.Application.Abstractions;

/// <summary>
/// Uma pessoa foi gravada por outra operação entre a leitura e a gravação (RNF-03): a alterada, no conflito de edição, ou a pessoa
/// vendedora protegida, na regra entre pessoas (D23 da atividade 6.5).
/// </summary>
/// <remarks>Lançada pelo <see cref="IUnitOfWork.SaveChangesAsync"/>, que já descartou as alterações pendentes.</remarks>
public sealed class ConflitoDeEdicaoException(IReadOnlyList<Guid> pessoaIds, Exception innerException)
    : Exception("A pessoa foi gravada por outra operação depois da leitura.", innerException)
{
    /// <summary>As pessoas cuja versão não conferiu; o banco para na primeira, e por isso a lista pode não trazer todas.</summary>
    public IReadOnlyList<Guid> PessoaIds { get; } = pessoaIds;
}
