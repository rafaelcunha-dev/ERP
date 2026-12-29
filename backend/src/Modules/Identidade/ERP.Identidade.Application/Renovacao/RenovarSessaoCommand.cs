namespace ERP.Identidade.Application.Renovacao;

/// <summary>Pedido de renovação com o token de renovação da sessão, sem e-mail nem senha (RF-ID-02).</summary>
public sealed record RenovarSessaoCommand(string? TokenDeRenovacao)
{
    /// <summary>Não revela o token, que é um segredo do cliente (D11 da atividade 5.6).</summary>
    public override string ToString() => "RenovarSessaoCommand { TokenDeRenovacao = (oculto) }";
}
