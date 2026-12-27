using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Pessoas.Infrastructure.Persistence.Configurations;

/// <summary>Tabela dos contatos (RN-23): ligada à pessoa por FK composta e clusterizada pela pessoa dona (D2, D4 e D8 da Etapa 04).</summary>
internal sealed class ContatoConfiguration : IEntityTypeConfiguration<Contato>
{
    public void Configure(EntityTypeBuilder<Contato> builder)
    {
        builder.ToTable("Contatos");

        builder.HasKey(c => c.Id).IsClustered(false);
        builder.Property(c => c.Id).ValueGeneratedNever(); // O Id é gerado no domínio (Entity).
        builder.Property<Guid>(TenantDbContext.TenantIdProperty);
        builder.Property<Guid>(PessoaConfiguration.PessoaIdProperty);

        // FK composta para a chave alternativa da pessoa; cascata na exclusão definitiva (D4).
        // O contato retirado da lista pela pessoa é apagado no SaveChanges (relação obrigatória).
        builder.HasOne<Pessoa>()
            .WithMany(p => p.Contatos)
            .HasForeignKey(TenantDbContext.TenantIdProperty, PessoaConfiguration.PessoaIdProperty)
            .HasPrincipalKey(TenantDbContext.TenantIdProperty, nameof(Pessoa.Id))
            .OnDelete(DeleteBehavior.Cascade);

        // D8: tabela clusterizada pela pessoa dona; único porque contém o Id.
        builder.HasIndex(TenantDbContext.TenantIdProperty, PessoaConfiguration.PessoaIdProperty, nameof(Contato.Id))
            .IsUnique()
            .IsClustered();

        // Sem contato principal e sem unicidade do e-mail (RN-23).
        builder.Property(c => c.Nome).HasMaxLength(100);
        builder.Property(c => c.Departamento).HasMaxLength(50);
        builder.Property(c => c.Email).HasMaxLength(100);
        builder.Property(c => c.Celular).HasMaxLength(15);
        builder.Property(c => c.Telefone).HasMaxLength(20);
    }
}
