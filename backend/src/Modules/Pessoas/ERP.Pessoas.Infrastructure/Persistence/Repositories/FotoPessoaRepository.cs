using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Persistence.Repositories;

/// <summary>Porta de escrita da foto no PessoasDbContext (D5 da atividade 6.7): a foto nova entra na empresa atual pelo interceptor de empresa, e a lida fica rastreada para a troca ou a remoção (ADR 0003).</summary>
internal sealed class FotoPessoaRepository(PessoasDbContext contexto) : IFotoPessoaRepository
{
    // O filtro de empresa vale: a foto de outra empresa não é encontrada (ADR 0003).
    public Task<FotoPessoa?> ObterAsync(Guid pessoaId, CancellationToken cancellationToken) =>
        contexto.Set<FotoPessoa>().SingleOrDefaultAsync(f => f.Id == pessoaId, cancellationToken);

    public void Adicionar(FotoPessoa foto) => contexto.Set<FotoPessoa>().Add(foto);

    public void Remover(FotoPessoa foto) => contexto.Set<FotoPessoa>().Remove(foto);
}
