using ERP.Pessoas.Application;
using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pessoas.Infrastructure.Persistence.Consultas;

/// <summary>Porta de leitura no PessoasDbContext: os filtros de empresa e de exclusão valem em todas as perguntas (ADR 0003 e ADR 0004).</summary>
internal sealed class PessoaConsultas(PessoasDbContext contexto) : IPessoaConsultas
{
    public Task<PessoaDto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        throw new NotImplementedException("A projeção da pessoa entra no passo 6b da D12.");

    // A comparação sem diferença de caixa vem da collation da coluna (D7 da atividade 4.7).
    public Task<bool> EmailEmUsoAsync(string email, CancellationToken cancellationToken) =>
        contexto.Pessoas.AnyAsync(p => p.Email == email, cancellationToken);

    public Task<bool> DocumentoEmUsoAsync(string documento, CancellationToken cancellationToken)
    {
        Documento procurado = PessoaConfiguration.DocumentoDoNumero(documento);
        return contexto.Pessoas.AnyAsync(p => p.Documento == procurado, cancellationToken);
    }

    // O vendedor inativo e a pessoa bloqueada continuam reservando o código (CA-130 e CA-289).
    public Task<bool> CodigoVendedorEmUsoAsync(string codigo, CancellationToken cancellationToken) =>
        contexto.Pessoas.AnyAsync(
            p => p.Vendedor != null && !p.Vendedor.Retirado && p.Vendedor.Codigo == codigo,
            cancellationToken);

    public Task<bool> VendedorAptoAsync(Guid pessoaId, CancellationToken cancellationToken) =>
        contexto.Pessoas.AnyAsync(
            p => p.Id == pessoaId
                && p.Situacao == SituacaoPessoa.Ativa
                && p.Vendedor != null
                && !p.Vendedor.Retirado
                && p.Vendedor.Ativo,
            cancellationToken);
}
