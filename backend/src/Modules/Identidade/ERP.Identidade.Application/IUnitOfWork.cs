namespace ERP.Identidade.Application;

/// <summary>Unidade de trabalho da Identidade (ADR 0002, seção 4): grava de uma vez as alterações do caso de uso.</summary>
public interface IUnitOfWork
{
    /// <summary>Grava as alterações pendentes numa única operação atômica; cada caso de uso chama uma vez.</summary>
    /// <exception cref="ConflitoDeGravacaoException">Outra operação gravou a mesma linha depois da leitura (D16 da atividade 5.6); as alterações pendentes são descartadas, e uma nova leitura traz os dados gravados.</exception>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
