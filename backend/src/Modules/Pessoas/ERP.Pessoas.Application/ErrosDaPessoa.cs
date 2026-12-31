using ERP.Pessoas.Application.Alteracao;
using ERP.SharedKernel;

namespace ERP.Pessoas.Application;

/// <summary>Erros dos casos de uso do Cadastro de Pessoas que não vêm do domínio.</summary>
internal static class ErrosDaPessoa
{
    /// <summary>A mesma recusa para a pessoa inexistente e a de outra empresa (RF-10 e RN-24); 404 (ADR 0006, seção 2).</summary>
    public static readonly Error NaoEncontrada =
        new("Pessoa.NaoEncontrada", "A pessoa não foi encontrada.", ErrorType.NotFound);

    /// <summary>A pessoa existe, mas não tem foto (D2 e D19 da atividade 6.7): 404 com código próprio, para o cliente separar da pessoa não encontrada.</summary>
    public static readonly Error FotoNaoEncontrada =
        new("Pessoa.Foto.NaoEncontrada", "A pessoa não tem foto.", ErrorType.NotFound);

    /// <summary>A versão enviada está vazia ou não é Base64 válido (CA-E06-09); 400 no campo da versão.</summary>
    public static readonly Error VersaoInvalida =
        new("Pessoa.Versao.Invalida", "A versão da pessoa não é válida.", field: nameof(AlterarPessoaCommand.Versao));

    /// <summary>Outra operação gravou a pessoa desde que o usuário a abriu (RNF-03); 409 (ADR 0006, seção 2).</summary>
    public static readonly Error ConflitoDeEdicao = new(
        "Pessoa.ConflitoDeEdicao",
        "A pessoa foi alterada por outro usuário e precisa ser aberta de novo.",
        ErrorType.Conflict);

    /// <summary>O mesmo endereço ou contato veio mais de uma vez na alteração (D5 da atividade 6.1); 400 no campo do segundo item.</summary>
    public static readonly Error ItemRepetido =
        new("Pessoa.ItemRepetido", "O mesmo endereço ou contato foi enviado mais de uma vez.");
}
