using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence.Configurations;
using ERP.Pessoas.Infrastructure.Persistence.Consultas;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Persistence.Repositories;

/// <summary>Porta de escrita no PessoasDbContext: a pessoa nova entra na empresa atual pelo interceptor de empresa (ADR 0003), e a pessoa existente é lida inteira, com a versão conferida (RNF-03).</summary>
internal sealed class PessoaRepository(PessoasDbContext contexto) : IPessoaRepository
{
    public void Adicionar(Pessoa pessoa) => contexto.Pessoas.Add(pessoa);

    public Task<Pessoa?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        PessoasInteiras().SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    // A mesma condição da consulta prévia (PessoaConsultas), para o aviso e a operação verem os mesmos clientes.
    public async Task<IReadOnlyList<Pessoa>> ObterClientesComVinculoGuardadoAsync(Guid vendedorId, CancellationToken cancellationToken) =>
        await PessoasInteiras().Where(PessoaConsultas.ComVinculoGuardado(vendedorId)).ToListAsync(cancellationToken);

    // Com as partes carregadas, o EF Core as apaga antes da pessoa, na mesma transação; a cascata do banco cobre o que não estiver carregado (ADR 0004).
    public void Remover(Pessoa pessoa) => contexto.Pessoas.Remove(pessoa);

    // A versão lida é também o valor que a gravação confere no WHERE da rowversion.
    public bool VersaoConfere(Pessoa pessoa, byte[] versao) =>
        contexto.Entry(pessoa).Property<byte[]>(PessoaConfiguration.RowVersionProperty).OriginalValue
            .AsSpan().SequenceEqual(versao);

    // Só a raiz, sem as partes: a versão é a da pessoa (D5 da Etapa 04). A mesma instância é usada se a pessoa já estiver carregada.
    // Uma propriedade marcada sem mudar o valor gera o UPDATE com a condição da rowversion; a entidade inteira marcaria a exclusão.
    // Os filtros de empresa e de exclusão valem: a pessoa de outra empresa e a excluída não são encontradas (ADR 0003 e ADR 0004).
    public async Task ProtegerVendedorAsync(Guid vendedorId, CancellationToken cancellationToken)
    {
        Pessoa? vendedor = contexto.Pessoas.Local.SingleOrDefault(p => p.Id == vendedorId)
            ?? await contexto.Pessoas.SingleOrDefaultAsync(p => p.Id == vendedorId, cancellationToken);
        if (vendedor is not null)
        {
            contexto.Entry(vendedor).Property(p => p.Situacao).IsModified = true;
        }
    }

    // Só o filtro de exclusão é desligado: a pessoa excluída é lida para o domínio recusar ou permitir a operação, e o de empresa continua (ADR 0003 e ADR 0004).
    // AsSingleQuery: com duas coleções, o EF Core avisa sobre a consulta cartesiana, e o aviso vira exceção.
    private IQueryable<Pessoa> PessoasInteiras() =>
        contexto.Pessoas
            .IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter])
            .Include(p => p.Cliente)
            .Include(p => p.Fornecedor)
            .Include(p => p.Vendedor)
            .Include(p => p.Transportadora)
            .Include(p => p.Colaborador)
            .Include(p => p.Enderecos)
            .Include(p => p.Contatos)
            .AsSingleQuery();
}
