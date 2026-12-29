using ERP.Identidade.Application;
using ERP.Identidade.Domain;
using ERP.Identidade.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ERP.Identidade.Infrastructure.Persistence;

/// <summary>DbContext da Identidade (schema identidade): empresas, usuários e sessões são tabelas de plataforma, fora do isolamento por empresa, por isso não herda do TenantDbContext (ADR 0005, seção 2).</summary>
/// <remarks>É também a unidade de trabalho da Identidade: o SaveChangesAsync do DbContext cumpre o IUnitOfWork (ADR 0002, seção 4).</remarks>
internal sealed class IdentidadeDbContext(DbContextOptions<IdentidadeDbContext> options) : DbContext(options), IUnitOfWork
{
    public const string Schema = "identidade";

    /// <summary>
    /// Opções do SQL Server que toda criação do contexto usa: o histórico das migrations fica no schema do módulo
    /// (D6 da atividade 4.6 e CA-E05-03), pois o padrão do EF é o dbo mesmo com o HasDefaultSchema.
    /// </summary>
    public static void ConfigureSqlServer(SqlServerDbContextOptionsBuilder sqlServer) =>
        sqlServer.MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schema);

    public DbSet<Empresa> Empresas => Set<Empresa>();

    public DbSet<Usuario> Usuarios => Set<Usuario>();

    public DbSet<Sessao> Sessoes => Set<Sessao>();

    /// <summary>Traduz o conflito do EF Core para o da Application (D16 da atividade 5.6) e descarta as alterações pendentes, para a releitura trazer os dados gravados (D17).</summary>
    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException conflito)
        {
            ChangeTracker.Clear();
            throw new ConflitoDeGravacaoException(conflito);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfiguration(new EmpresaConfiguration());
        modelBuilder.ApplyConfiguration(new UsuarioConfiguration());
        modelBuilder.ApplyConfiguration(new SessaoConfiguration());
    }
}
