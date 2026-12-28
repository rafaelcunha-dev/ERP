namespace ERP.Identidade.Application;

/// <summary>A gravação encontrou a linha alterada por outra operação depois da leitura (concorrência otimista; D16 da atividade 5.6).</summary>
/// <remarks>Lançada pelo <see cref="IUnitOfWork"/> no lugar da exceção do EF Core, que a Application não conhece (ADR 0002).</remarks>
public sealed class ConflitoDeGravacaoException(Exception innerException)
    : Exception("Outra operação gravou a mesma linha depois da leitura.", innerException);
