namespace ERP.Pessoas.Application.Abstractions;

/// <summary>Valor único recusado pelo banco na gravação: outra operação gravou o mesmo valor depois da consulta (RNF-03; CA-449).</summary>
/// <remarks>Lançada pelo <see cref="IUnitOfWork.SaveChangesAsync"/>, que já descartou as alterações pendentes.</remarks>
public sealed class ValorUnicoEmUsoException(ValorUnico valor, Exception innerException)
    : Exception($"Outra operação gravou o mesmo valor único ({valor}) depois da consulta.", innerException)
{
    public ValorUnico Valor { get; } = valor;
}
