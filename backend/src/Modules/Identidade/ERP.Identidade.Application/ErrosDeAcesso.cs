using ERP.Identidade.Domain;
using ERP.SharedKernel;

namespace ERP.Identidade.Application;

/// <summary>Erros do login (RF-ID-01, RN-ID-09 e RN-ID-10); os de situação valem também para a renovação (RF-ID-02 e RN-ID-13), cuja recusa do token é o Sessao.ErroEncerrada.</summary>
/// <remarks>Público para a Api escolher o código HTTP pelo erro (D20 da atividade 5.6).</remarks>
public static class ErrosDeAcesso
{
    public static readonly Error EmailObrigatorio = new("Login.Email.Obrigatorio", "O e-mail é obrigatório.");

    public static readonly Error SenhaObrigatoria = new("Login.Senha.Obrigatoria", "A senha é obrigatória.");

    /// <summary>A mesma resposta para o e-mail inexistente e a senha errada (RN-ID-09).</summary>
    public static readonly Error CredenciaisInvalidas = new("Login.CredenciaisInvalidas", "E-mail ou senha inválidos.");

    public static readonly Error EmpresaSuspensa = new("Acesso.Empresa.Suspensa", "O acesso da empresa está suspenso.");

    public static readonly Error EmpresaCancelada = new("Acesso.Empresa.Cancelada", "O acesso da empresa foi cancelado.");

    public static readonly Error UsuarioBloqueado = new("Acesso.Usuario.Bloqueado", "O usuário está bloqueado.");

    /// <summary>Erro da situação que impede o acesso, ou null; a empresa antes do usuário (RN-ID-10 e CA-ID-58).</summary>
    internal static Error? Impedimento(Empresa empresa, Usuario usuario) => (empresa.Situacao, usuario.Situacao) switch
    {
        (SituacaoEmpresa.Suspensa, _) => EmpresaSuspensa,
        (SituacaoEmpresa.Cancelada, _) => EmpresaCancelada,
        (_, SituacaoUsuario.Bloqueado) => UsuarioBloqueado,
        _ => null,
    };
}
