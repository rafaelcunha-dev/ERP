using ERP.SharedKernel;

namespace ERP.Identidade.Application;

/// <summary>Erros dos comandos de administração que não são regra de um dado (RF-ID-04; D5 da atividade 5.8); os de forma e de situação vêm do domínio.</summary>
/// <remarks>Interno: o comando só exibe a mensagem; os testes conferem o texto do requisito.</remarks>
internal static class ErrosDeCadastro
{
    /// <summary>Unicidade do CNPJ no sistema, em qualquer situação (RN-ID-01; CA-ID-09 e CA-ID-10).</summary>
    public static readonly Error CnpjJaCadastrado = new("Empresa.Cnpj.JaCadastrado", "O CNPJ já está cadastrado.");

    /// <summary>CNPJ bem formado, sem empresa cadastrada (RF-ID-04).</summary>
    public static readonly Error EmpresaNaoEncontrada = new("Empresa.NaoEncontrada", "A empresa não foi encontrada.");

    /// <summary>Cadastro de usuário sem o CNPJ da empresa (RN-ID-06 · INV-ID-01; CA-ID-34).</summary>
    public static readonly Error EmpresaObrigatoria = new("Usuario.Empresa.Obrigatoria", "A empresa é obrigatória.");

    /// <summary>Unicidade do e-mail no sistema, sem diferença de caixa e em qualquer situação (RN-ID-05; CA-ID-31 a CA-ID-33).</summary>
    public static readonly Error EmailJaCadastrado = new("Usuario.Email.JaCadastrado", "O e-mail já está cadastrado.");

    /// <summary>E-mail não informado na identificação do usuário (RN-ID-05; D10 da atividade 5.8).</summary>
    public static readonly Error EmailObrigatorio = new("Usuario.Email.Obrigatorio", "O e-mail é obrigatório.");

    /// <summary>E-mail sem usuário cadastrado (RF-ID-04; CA-ID-85).</summary>
    public static readonly Error UsuarioNaoEncontrado = new("Usuario.NaoEncontrado", "O usuário não foi encontrado.");
}
