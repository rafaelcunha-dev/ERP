namespace ERP.Identidade.Application;

/// <summary>Resposta do login e da renovação aceitos (RF-ID-01 e RF-ID-02; D18 da atividade 5.6): os dois tokens, o prazo do token de acesso, o nome do usuário e a razão social da empresa.</summary>
public sealed record AcessoConcedidoDto(
    string TokenDeAcesso,
    DateTimeOffset TokenDeAcessoExpiraEm,
    string TokenDeRenovacao,
    string NomeDoUsuario,
    string RazaoSocialDaEmpresa);
