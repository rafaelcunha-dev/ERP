namespace ERP.Pessoas.Application.Abstractions;

/// <summary>Unidade de trabalho do Cadastro de Pessoas (ADR 0002, seção 4): grava de uma vez as alterações do caso de uso.</summary>
public interface IUnitOfWork
{
    /// <summary>Grava as alterações pendentes numa única operação atômica; cada caso de uso chama uma vez.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
