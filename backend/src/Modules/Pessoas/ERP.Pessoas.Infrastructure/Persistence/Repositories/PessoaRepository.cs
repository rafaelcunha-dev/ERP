using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;

namespace ERP.Pessoas.Infrastructure.Persistence.Repositories;

/// <summary>Porta de escrita no PessoasDbContext: a pessoa nova entra na empresa atual pelo interceptor de empresa (ADR 0003).</summary>
internal sealed class PessoaRepository(PessoasDbContext contexto) : IPessoaRepository
{
    public void Adicionar(Pessoa pessoa) => contexto.Pessoas.Add(pessoa);
}
