using ERP.SharedKernel;

namespace ERP.Pessoas.Application;

/// <summary>Erros dos casos de uso do Cadastro de Pessoas que não vêm do domínio.</summary>
internal static class ErrosDaPessoa
{
    /// <summary>A mesma recusa para a pessoa inexistente e a de outra empresa (RF-10 e RN-24); 404 (ADR 0006, seção 2).</summary>
    public static readonly Error NaoEncontrada =
        new("Pessoa.NaoEncontrada", "A pessoa não foi encontrada.", ErrorType.NotFound);
}
