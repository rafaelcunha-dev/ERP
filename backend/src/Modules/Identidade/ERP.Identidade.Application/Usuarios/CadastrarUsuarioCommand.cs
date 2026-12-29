namespace ERP.Identidade.Application.Usuarios;

/// <summary>Pedido de cadastro de usuário na empresa indicada pelo CNPJ, com os dados e a senha como digitados (RF-ID-04 e RN-ID-14).</summary>
public sealed record CadastrarUsuarioCommand(string? Cnpj, string? Nome, string? Email, string? Senha)
{
    /// <summary>Não revela a senha, que nunca é exibida (RN-ID-07 e RN-ID-14).</summary>
    public override string ToString() =>
        $"CadastrarUsuarioCommand {{ Cnpj = {Cnpj}, Nome = {Nome}, Email = {Email}, Senha = (oculta) }}";
}
