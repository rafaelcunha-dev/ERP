using ERP.Identidade.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Identidade.Infrastructure.Persistence.Configurations;

/// <summary>Tabela da empresa (D2 e D3 da atividade 5.5): chave clusterizada no Id e CNPJ único no sistema, em qualquer situação (RN-ID-01).</summary>
internal sealed class EmpresaConfiguration : IEntityTypeConfiguration<Empresa>
{
    public void Configure(EntityTypeBuilder<Empresa> builder)
    {
        builder.ToTable("Empresas");

        // D2: Id clusterizado; sem TenantId, a chave composta do Cadastro de Pessoas não se aplica.
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever(); // O Id é gerado no domínio (Entity).

        // Só os dígitos (RN-ID-01); a leitura reconstrói pela fábrica do domínio.
        builder.Property(e => e.Cnpj)
            .HasConversion(cnpj => cnpj.Numero, numero => Cnpj.Criar(numero).Value)
            .HasMaxLength(14);
        builder.Property(e => e.RazaoSocial).HasMaxLength(150);

        // Sem filtro: o CNPJ de uma empresa cancelada também conta (CA-ID-10).
        builder.HasIndex(e => e.Cnpj).IsUnique();
    }
}
