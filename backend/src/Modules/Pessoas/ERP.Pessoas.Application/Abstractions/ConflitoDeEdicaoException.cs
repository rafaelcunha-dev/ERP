namespace ERP.Pessoas.Application.Abstractions;

/// <summary>A pessoa foi gravada por outra operação entre a leitura e a gravação da alteração (RNF-03, conflito de edição).</summary>
/// <remarks>Lançada pelo <see cref="IUnitOfWork.SaveChangesAsync"/>, que já descartou as alterações pendentes.</remarks>
public sealed class ConflitoDeEdicaoException(Exception innerException)
    : Exception("A pessoa foi gravada por outra operação depois da leitura.", innerException);
