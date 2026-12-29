namespace ERP.Identidade.Application.Tests.Dubles;

/// <summary>Relógio parado no instante dado (D12 da atividade 5.6).</summary>
internal sealed class RelogioDeTeste(DateTimeOffset agora) : TimeProvider
{
    public DateTimeOffset Agora { get; set; } = agora;

    public override DateTimeOffset GetUtcNow() => Agora;
}
