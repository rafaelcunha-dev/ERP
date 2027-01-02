namespace ERP.Identidade.Application;

/// <summary>Resposta do login e da renovação aceitos (RF-ID-01 e RF-ID-02; D18 da atividade 5.6): os dois tokens, o prazo do token de acesso, o fim da sessão, o nome do usuário e a razão social da empresa.</summary>
/// <remarks>O fim da sessão, 12 horas desde o login (RN-ID-11), serve à Api para o prazo do cookie do token de renovação (ADR 0009, seção 2).</remarks>
public sealed record AcessoConcedidoDto(
    string TokenDeAcesso,
    DateTimeOffset TokenDeAcessoExpiraEm,
    string TokenDeRenovacao,
    DateTimeOffset SessaoExpiraEm,
    string NomeDoUsuario,
    string RazaoSocialDaEmpresa);
