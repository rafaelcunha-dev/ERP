using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Application.Abstractions;

/// <summary>Porta de escrita do Cadastro de Pessoas (ADR 0002, seções 3 e 4): o agregado entra e sai inteiro.</summary>
public interface IPessoaRepository
{
    /// <summary>Inclui a pessoa nova, gravada no próximo <see cref="IUnitOfWork.SaveChangesAsync"/>, na empresa atual.</summary>
    void Adicionar(Pessoa pessoa);
}
