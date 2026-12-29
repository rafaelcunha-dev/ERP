namespace ERP.Identidade.Application.Usuarios;

/// <summary>Pedido de redefinição da senha do usuário indicado pelo e-mail, com a nova senha como digitada (RF-ID-04, RN-ID-14 e RN-ID-17).</summary>
public sealed record RedefinirSenhaCommand(string? Email, string? Senha)
{
    /// <summary>Não revela a senha, que nunca é exibida (RN-ID-07 e RN-ID-14).</summary>
    public override string ToString() => $"RedefinirSenhaCommand {{ Email = {Email}, Senha = (oculta) }}";
}
