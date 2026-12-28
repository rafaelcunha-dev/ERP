namespace ERP.Identidade.Application.Login;

/// <summary>Pedido de login com o e-mail e a senha como digitados (RF-ID-01); sem empresa, que vem do usuário.</summary>
public sealed record FazerLoginCommand(string? Email, string? Senha)
{
    /// <summary>Não revela a senha, que nunca é exibida (RN-ID-07).</summary>
    public override string ToString() => $"FazerLoginCommand {{ Email = {Email}, Senha = (oculta) }}";
}
