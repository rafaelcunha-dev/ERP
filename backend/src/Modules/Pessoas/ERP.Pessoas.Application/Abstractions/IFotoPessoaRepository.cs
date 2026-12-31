using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application.Abstractions;

/// <summary>Porta de escrita da foto da pessoa (ADR 0007; D5 da atividade 6.7): a foto fica fora do agregado, e ler a pessoa nunca carrega os bytes.</summary>
/// <remarks>
/// Outra operação que grave a foto da mesma pessoa, ou apague a pessoa, entre a leitura e o <see cref="IUnitOfWork.SaveChangesAsync"/>
/// faz a gravação lançar a <see cref="ConflitoDeEdicaoException"/> com o id da pessoa (D20).
/// </remarks>
public interface IFotoPessoaRepository
{
    /// <summary>A foto da pessoa da empresa atual, para a troca ou a remoção, gravadas no próximo <see cref="IUnitOfWork.SaveChangesAsync"/>; null quando a pessoa não tem foto, não existe ou é de outra empresa (ADR 0003).</summary>
    Task<FotoPessoa?> ObterAsync(Guid pessoaId, CancellationToken cancellationToken);

    /// <summary>Inclui a foto nova, gravada no próximo <see cref="IUnitOfWork.SaveChangesAsync"/>, na empresa atual.</summary>
    void Adicionar(FotoPessoa foto);

    /// <summary>Remove a foto no próximo <see cref="IUnitOfWork.SaveChangesAsync"/>.</summary>
    void Remover(FotoPessoa foto);
}
