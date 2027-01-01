namespace ERP.Pessoas.Application.Tests.Dubles;

/// <summary>Relógio parado no instante dado.</summary>
internal sealed class RelogioDeTeste(DateTimeOffset agora) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => agora;
}
