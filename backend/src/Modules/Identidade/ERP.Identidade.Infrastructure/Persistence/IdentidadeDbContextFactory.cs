using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ERP.Identidade.Infrastructure.Persistence;

/// <summary>
/// Fábrica usada só pelo dotnet ef (D1 da atividade 4.6): monta o IdentidadeDbContext sem a aplicação e sem o DI.
/// A connection string vem do comando (--connection do database update) e não fica no repositório.
/// </summary>
internal sealed class IdentidadeDbContextFactory : IDesignTimeDbContextFactory<IdentidadeDbContext>
{
    public IdentidadeDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<IdentidadeDbContext>().UseSqlServer(IdentidadeDbContext.ConfigureSqlServer).Options);
}
