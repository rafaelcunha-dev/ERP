using ERP.Identidade.Application;

namespace ERP.Api.Identidade;

/// <summary>
/// Corpo do login e da renovação aceitos (ADR 0009, seção 2): o token de acesso, o prazo dele, o nome do usuário e a razão
/// social da empresa. O token de renovação e o fim da sessão vão só no cookie, fora do alcance do JavaScript.
/// </summary>
/// <remarks>Public porque a action pública o devolve.</remarks>
public sealed record AcessoConcedidoResponse(
    string TokenDeAcesso,
    DateTimeOffset TokenDeAcessoExpiraEm,
    string NomeDoUsuario,
    string RazaoSocialDaEmpresa)
{
    public static AcessoConcedidoResponse De(AcessoConcedidoDto acesso)
    {
        ArgumentNullException.ThrowIfNull(acesso);

        return new(acesso.TokenDeAcesso, acesso.TokenDeAcessoExpiraEm, acesso.NomeDoUsuario, acesso.RazaoSocialDaEmpresa);
    }
}
