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
}
