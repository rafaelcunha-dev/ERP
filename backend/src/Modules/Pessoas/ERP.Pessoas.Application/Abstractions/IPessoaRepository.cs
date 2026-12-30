using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application.Abstractions;

/// <summary>Porta de escrita do Cadastro de Pessoas (ADR 0002, seções 3 e 4): o agregado entra e sai inteiro.</summary>
public interface IPessoaRepository
{
    /// <summary>Inclui a pessoa nova, gravada no próximo <see cref="IUnitOfWork.SaveChangesAsync"/>, na empresa atual.</summary>
    void Adicionar(Pessoa pessoa);

    /// <summary>A pessoa da empresa atual com o id, com todas as partes e inclusive a excluída, para uma operação de escrita; null quando não existe ou é de outra empresa (ADR 0003).</summary>
    Task<Pessoa?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Se a versão enviada pelo usuário é a da pessoa lida por <see cref="ObterPorIdAsync"/> (RNF-03): diferente quando outra operação gravou a pessoa desde que o usuário a abriu.</summary>
    /// <remarks>A gravação feita entre a leitura e o <see cref="IUnitOfWork.SaveChangesAsync"/> é recusada pela própria gravação, com a <see cref="ConflitoDeEdicaoException"/>.</remarks>
    bool VersaoConfere(Pessoa pessoa, byte[] versao);
}
