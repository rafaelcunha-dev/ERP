using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Persistence.Repositories;

/// <summary>Porta de escrita no PessoasDbContext: a pessoa nova entra na empresa atual pelo interceptor de empresa (ADR 0003), e a pessoa existente é lida inteira, com a versão conferida (RNF-03).</summary>
internal sealed class PessoaRepository(PessoasDbContext contexto) : IPessoaRepository
{
    public void Adicionar(Pessoa pessoa) => contexto.Pessoas.Add(pessoa);

    // Só o filtro de exclusão é desligado: a pessoa excluída é lida para o domínio recusar a operação, e o de empresa continua (ADR 0003 e ADR 0004).
    // AsSingleQuery: com duas coleções, o EF Core avisa sobre a consulta cartesiana, e o aviso vira exceção.
    public Task<Pessoa?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        contexto.Pessoas
            .IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter])
            .Include(p => p.Cliente)
            .Include(p => p.Fornecedor)
            .Include(p => p.Vendedor)
            .Include(p => p.Transportadora)
            .Include(p => p.Colaborador)
            .Include(p => p.Enderecos)
            .Include(p => p.Contatos)
            .AsSingleQuery()
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    // A versão lida é também o valor que a gravação confere no WHERE da rowversion.
    public bool VersaoConfere(Pessoa pessoa, byte[] versao) =>
        contexto.Entry(pessoa).Property<byte[]>(PessoaConfiguration.RowVersionProperty).OriginalValue
            .AsSpan().SequenceEqual(versao);
}
