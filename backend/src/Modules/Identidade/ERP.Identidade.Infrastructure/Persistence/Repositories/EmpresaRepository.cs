using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using Microsoft.EntityFrameworkCore;

namespace ERP.Identidade.Infrastructure.Persistence.Repositories;

/// <summary>Empresa no IdentidadeDbContext, sem filtro de empresa (ADR 0005, seção 2).</summary>
internal sealed class EmpresaRepository(IdentidadeDbContext contexto) : IEmpresaRepository
{
    public Task<Empresa?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        contexto.Empresas.SingleOrDefaultAsync(e => e.Id == id, cancellationToken);

    // A conversão do CNPJ (EmpresaConfiguration) compara só os dígitos, pelo índice único.
    public Task<Empresa?> ObterPorCnpjAsync(Cnpj cnpj, CancellationToken cancellationToken) =>
        contexto.Empresas.SingleOrDefaultAsync(e => e.Cnpj == cnpj, cancellationToken);

    public void Adicionar(Empresa empresa) => contexto.Empresas.Add(empresa);
}
