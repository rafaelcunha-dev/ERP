namespace ERP.Identidade.Application.Saida;

/// <summary>Pedido de saída com o token de renovação da sessão (RF-ID-03).</summary>
public sealed record SairCommand(string? TokenDeRenovacao)
{
    /// <summary>Não revela o token, que é um segredo do cliente (D11 da atividade 5.6).</summary>
    public override string ToString() => "SairCommand { TokenDeRenovacao = (oculto) }";
}
