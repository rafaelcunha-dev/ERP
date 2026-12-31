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

    /// <summary>
    /// Protege o vínculo novo com a pessoa vendedora (RN-16 e RNF-03; D23 da atividade 6.5): lê a versão da pessoa da empresa atual
    /// e não excluída e a grava junto no próximo <see cref="IUnitOfWork.SaveChangesAsync"/>, sem mudar os seus dados. Chamado antes
    /// da consulta da aptidão; se outra operação gravar a pessoa nesse meio-tempo, a gravação lança a
    /// <see cref="ConflitoDeEdicaoException"/> com o id dela. Sem pessoa encontrada, não faz nada: a consulta da aptidão recusa.
    /// </summary>
    Task ProtegerVendedorAsync(Guid vendedorId, CancellationToken cancellationToken);

    /// <summary>Os clientes da empresa atual com vínculo guardado com a pessoa vendedora (RN-28): excluídos ou com o papel Cliente retirado, inteiros, para a exclusão definitiva desfazer o vínculo na mesma gravação; a própria pessoa não entra.</summary>
    Task<IReadOnlyList<Pessoa>> ObterClientesComVinculoGuardadoAsync(Guid vendedorId, CancellationToken cancellationToken);

    /// <summary>Remove a pessoa, com as suas partes, no próximo <see cref="IUnitOfWork.SaveChangesAsync"/> (ADR 0004: a remoção é a exclusão definitiva, e quem a permite é o domínio).</summary>
    void Remover(Pessoa pessoa);
}
