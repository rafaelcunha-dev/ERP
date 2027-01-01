using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Pessoas.Infrastructure.Persistence.Configurations;

/// <summary>Tabela da foto da pessoa (ADR 0007; D5, D14, D16 e D17 da atividade 6.7): fora do agregado, com o Id da pessoa, ligada a ela por FK composta, com cascata na exclusão definitiva, e clusterizada pela pessoa.</summary>
internal sealed class FotoPessoaConfiguration : IEntityTypeConfiguration<FotoPessoa>
{
    // Compara o conteúdo, e não o array: o padrão de ReadOnlyMemory<byte> compara a referência.
    private static readonly ValueComparer<ReadOnlyMemory<byte>> _comparadorDoConteudo = new(
        (a, b) => MesmoConteudo(a, b),
        conteudo => conteudo.Length,
        conteudo => conteudo); // A Foto não muda depois de criada (D12): a cópia não é necessária.

    public void Configure(EntityTypeBuilder<FotoPessoa> builder)
    {
        builder.ToTable("Fotos");

        builder.HasKey(f => f.Id).IsClustered(false);
        builder.Property(f => f.Id).ValueGeneratedNever(); // O Id é o da pessoa (D14).
        builder.Property<Guid>(TenantDbContext.TenantIdProperty);

        // FK composta para a chave alternativa da pessoa, pelo próprio Id; cascata na exclusão definitiva (D5).
        // Sem navegação na Pessoa: ler a pessoa não carrega a foto.
        builder.HasOne<Pessoa>()
            .WithOne()
            .HasForeignKey<FotoPessoa>(TenantDbContext.TenantIdProperty, nameof(FotoPessoa.Id))
            .HasPrincipalKey<Pessoa>(TenantDbContext.TenantIdProperty, nameof(Pessoa.Id))
            .OnDelete(DeleteBehavior.Cascade);

        // No máximo uma foto por pessoa e tabela clusterizada pela pessoa, como os papéis (D8 da Etapa 04).
        builder.HasIndex(TenantDbContext.TenantIdProperty, nameof(FotoPessoa.Id))
            .IsUnique()
            .IsClustered();

        // Colunas Foto_Tipo (int) e Foto_Conteudo (varbinary(max)), na mesma tabela (D17).
        // As duas propriedades da Foto só têm get: sem a declaração explícita, o EF Core não as mapeia.
        builder.ComplexProperty(f => f.Foto, foto =>
        {
            foto.Property(f => f.Tipo);
            foto.Property(f => f.Conteudo).HasConversion(
                conteudo => conteudo.ToArray(),
                bytes => new ReadOnlyMemory<byte>(bytes),
                _comparadorDoConteudo);
        });
    }

    private static bool MesmoConteudo(ReadOnlyMemory<byte> a, ReadOnlyMemory<byte> b) => a.Span.SequenceEqual(b.Span);
}
