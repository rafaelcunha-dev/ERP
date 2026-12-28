namespace ERP.Identidade.Application.Login;

/// <summary>Resposta do login aceito (RF-ID-01): os dois tokens, o prazo do token de acesso, o nome do usuário e a razão social da empresa.</summary>
public sealed record LoginAceito(
    string TokenDeAcesso,
    DateTimeOffset TokenDeAcessoExpiraEm,
    string TokenDeRenovacao,
    string NomeDoUsuario,
    string RazaoSocialDaEmpresa);
