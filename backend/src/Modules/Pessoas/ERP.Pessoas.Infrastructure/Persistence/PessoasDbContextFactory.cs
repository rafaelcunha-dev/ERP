using ERP.BuildingBlocks.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ERP.Pessoas.Infrastructure.Persistence;

/// <summary>
/// Fábrica usada só pelo dotnet ef (D1 da atividade 4.6): monta o PessoasDbContext sem a aplicação e sem o DI.
/// A connection string vem do comando (--connection do database update) e não fica no repositório.
/// </summary>
internal sealed class PessoasDbContextFactory : IDesignTimeDbContextFactory<PessoasDbContext>
{
    public PessoasDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PessoasDbContext>().UseSqlServer(PessoasDbContext.ConfigureSqlServer).Options, new SemEmpresa());

    /// <summary>Sem empresa: a ferramenta não lê nem grava entidades com dono, e qualquer tentativa lança exceção (TESTE-09).</summary>
    private sealed class SemEmpresa : ITenantContext
    {
        public Guid? TenantId => null;
    }
}
