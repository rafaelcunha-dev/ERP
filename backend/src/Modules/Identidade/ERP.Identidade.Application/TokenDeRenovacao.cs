namespace ERP.Identidade.Application;

/// <summary>Token de renovação: o valor vai ao cliente, e só o hash é guardado (ADR 0005, seção 6).</summary>
public sealed record TokenDeRenovacao(string Valor, string Hash)
{
    /// <summary>Não revela o valor, que é um segredo do cliente.</summary>
    public override string ToString() => $"TokenDeRenovacao (oculto) {{ Hash = {Hash} }}";
}
