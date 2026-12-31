using ERP.BuildingBlocks.Application;
using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Application.Abstractions;
using ERP.Pessoas.Domain;
using ERP.Pessoas.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ERP.Pessoas.Infrastructure.Persistence;

/// <summary>DbContext do Cadastro de Pessoas (schema pessoas): o isolamento por empresa e a exclusão lógica vêm do TenantDbContext.</summary>
/// <remarks>É também a unidade de trabalho do Cadastro de Pessoas: o SaveChangesAsync do DbContext cumpre o IUnitOfWork (ADR 0002, seção 4).</remarks>
internal sealed class PessoasDbContext(DbContextOptions<PessoasDbContext> options, ITenantContext tenantContext)
    : TenantDbContext(options, tenantContext), IUnitOfWork
{
    public const string Schema = "pessoas";

    /// <summary>
    /// Opções do SQL Server que toda criação do contexto usa: o histórico das migrations fica no schema do módulo
    /// (D6 da atividade 4.6), pois o padrão do EF é o dbo mesmo com o HasDefaultSchema.
    /// </summary>
    public static void ConfigureSqlServer(SqlServerDbContextOptionsBuilder sqlServer) =>
        sqlServer.MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schema);

    // Índices únicos da Etapa 04 (D4 e D6), entre as aspas simples com que o SQL Server os cita na mensagem da violação.
    private static readonly (string Indice, ValorUnico Valor)[] _indicesUnicos =
    [
        ("'IX_Pessoas_TenantId_Email'", ValorUnico.Email),
        ("'IX_Pessoas_TenantId_Documento'", ValorUnico.Documento),
        ("'IX_Vendedores_TenantId_Codigo'", ValorUnico.CodigoVendedor),
    ];

    // Restrições da tabela da foto (D20 da atividade 6.7), com as aspas com que o SQL Server as cita: a chave estrangeira recusa a
    // foto da pessoa apagada depois da leitura (D7), e a chave primária e o índice único, a foto que outro envio incluiu antes.
    private static readonly string[] _restricoesDaFoto =
    [
        "\"FK_Fotos_Pessoas_TenantId_Id\"",
        "'PK_Fotos'",
        "'IX_Fotos_TenantId_Id'",
    ];

    /// <summary>
    /// Traduz a violação de um índice único para a Application (D22; CA-449) e as recusas da foto para o conflito de edição (D20 da
    /// atividade 6.7), e descarta as alterações pendentes, como a Identidade (D17 da atividade 5.6).
    /// </summary>
    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException erro)
        {
            // A rowversion mudou entre a leitura e a gravação (RNF-03), ou a foto lida já não existe (D20 da atividade 6.7): nada é
            // gravado. Os ids saem antes da limpeza do rastreamento.
            Guid[] pessoaIds = [.. erro.Entries.Select(PessoaDaEntrada).Distinct()];
            ChangeTracker.Clear();
            throw new ConflitoDeEdicaoException(pessoaIds, erro);
        }
        catch (DbUpdateException erro) when (ValorDoIndiceViolado(erro) is { } valor)
        {
            ChangeTracker.Clear();
            throw new ValorUnicoEmUsoException(valor, erro);
        }
        catch (DbUpdateException erro) when (PessoaDaFotoRecusada(erro) is { } pessoaId)
        {
            ChangeTracker.Clear();
            throw new ConflitoDeEdicaoException([pessoaId], erro);
        }
    }

    // Pelo texto, sem o SqlException, que o TESTE-08 proíbe fora da lista permitida; o nome do índice vem em qualquer idioma.
    // O valor duplicado vem depois do nome e pode citar outro índice (o código aceita qualquer caractere): vale o primeiro.
    // Outra recusa do banco não cita esses índices: a da foto é traduzida por PessoaDaFotoRecusada, e as demais seguem sem tradução.
    private static ValorUnico? ValorDoIndiceViolado(DbUpdateException erro)
    {
        string mensagem = erro.InnerException?.Message ?? string.Empty;
        return _indicesUnicos
            .Select(indice => (indice.Valor, Posicao: mensagem.IndexOf(indice.Indice, StringComparison.Ordinal)))
            .Where(indice => indice.Posicao >= 0)
            .OrderBy(indice => indice.Posicao)
            .Select(indice => (ValorUnico?)indice.Valor)
            .FirstOrDefault();
    }

    // Pelo texto, como os índices únicos; o id vem da foto que estava sendo gravada, que é o da pessoa (D14 da atividade 6.7).
    private static Guid? PessoaDaFotoRecusada(DbUpdateException erro)
    {
        string mensagem = erro.InnerException?.Message ?? string.Empty;
        return _restricoesDaFoto.Any(restricao => mensagem.Contains(restricao, StringComparison.Ordinal))
            ? erro.Entries.Select(entrada => entrada.Entity).OfType<FotoPessoa>().Select(foto => (Guid?)foto.Id).FirstOrDefault()
            : null;
    }

    // A própria pessoa, a dona da parte (papel, endereço ou contato) ou a da foto, cujo Id é o da pessoa (D14 da atividade 6.7).
    private static Guid PessoaDaEntrada(EntityEntry entrada) => entrada.Entity switch
    {
        Pessoa pessoa => pessoa.Id,
        FotoPessoa foto => foto.Id,
        _ => (Guid)entrada.Property(PessoaConfiguration.PessoaIdProperty).CurrentValue!,
    };

    /// <summary>Raiz do agregado: papéis, endereços e contatos são lidos e gravados pela Pessoa.</summary>
    public DbSet<Pessoa> Pessoas => Set<Pessoa>();

    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfiguration(new PessoaConfiguration());
        modelBuilder.ApplyConfiguration(new ClienteConfiguration());
        modelBuilder.ApplyConfiguration(new FornecedorConfiguration());
        modelBuilder.ApplyConfiguration(new VendedorConfiguration());
        modelBuilder.ApplyConfiguration(new TransportadoraConfiguration());
        modelBuilder.ApplyConfiguration(new ColaboradorConfiguration());
        modelBuilder.ApplyConfiguration(new EnderecoConfiguration());
        modelBuilder.ApplyConfiguration(new ContatoConfiguration());
        modelBuilder.ApplyConfiguration(new FotoPessoaConfiguration());
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAggregateRules();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ApplyAggregateRules();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>Regras de gravação do agregado (D5 e D6 da Etapa 04), antes do interceptor de empresa, que roda dentro do base.</summary>
    private void ApplyAggregateRules()
    {
        ChangeTracker.DetectChanges();
        CopyExclusionToVendedores();
        MarkPessoasWithChangedParts();
    }

    // D6: a cópia da marca de exclusão acompanha a pessoa, para o índice único do código de vendedor (RN-18).
    private void CopyExclusionToVendedores()
    {
        foreach (EntityEntry<Pessoa> pessoa in ChangeTracker.Entries<Pessoa>().ToList())
        {
            if (pessoa.State != EntityState.Modified || !pessoa.Property(p => p.Excluida).IsModified)
            {
                continue;
            }

            if (!pessoa.Reference(p => p.Vendedor).IsLoaded)
            {
                throw new InvalidOperationException("Exclusão ou restauração de uma pessoa sem o papel Vendedor carregado.");
            }

            if (pessoa.Entity.Vendedor is { } vendedor)
            {
                Entry(vendedor).Property<bool>(VendedorConfiguration.PessoaExcluidaProperty).CurrentValue = pessoa.Entity.Excluida;
            }
        }
    }

    // D5: qualquer parte alterada muda a versão da pessoa, para o conflito de edição (RNF-03).
    private void MarkPessoasWithChangedParts()
    {
        List<Guid> pessoaIds = [.. ChangeTracker.Entries()
            .Where(parte => parte.Entity is Papel or Endereco or Contato
                && parte.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(parte => (Guid)parte.Property(PessoaConfiguration.PessoaIdProperty).CurrentValue!)
            .Distinct()];

        foreach (Guid pessoaId in pessoaIds)
        {
            EntityEntry<Pessoa> pessoa = ChangeTracker.Entries<Pessoa>().SingleOrDefault(p => p.Entity.Id == pessoaId)
                ?? throw new InvalidOperationException("Parte do agregado gravada sem a pessoa carregada.");

            if (pessoa.State == EntityState.Unchanged)
            {
                pessoa.State = EntityState.Modified;
            }
        }
    }
}
