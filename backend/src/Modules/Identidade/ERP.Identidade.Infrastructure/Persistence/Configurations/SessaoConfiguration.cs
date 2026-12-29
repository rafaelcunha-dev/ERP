using ERP.Identidade.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Identidade.Infrastructure.Persistence.Configurations;

/// <summary>Tabela da sessão (D6 e D7 da atividade 5.5): hash do token vigente único, hashes já trocados numa coluna JSON e versão de linha contra duas renovações simultâneas (RN-ID-12).</summary>
internal sealed class SessaoConfiguration : IEntityTypeConfiguration<Sessao>
{
    /// <summary>Campo privado da Sessao com os hashes já trocados, mapeado sem propriedade pública (arquivo 26 da atividade 5.4); nas consultas, lido com EF.Property.</summary>
    public const string HashesTrocadosField = "_hashesTrocados";

    /// <summary>Shadow property da versão da linha, usada como token de concorrência (D7).</summary>
    public const string RowVersionProperty = "RowVersion";

    public void Configure(EntityTypeBuilder<Sessao> builder)
    {
        builder.ToTable("Sessoes");

        builder.HasKey(s => s.Id); // D2: Id clusterizado.
        builder.Property(s => s.Id).ValueGeneratedNever(); // O Id é gerado no domínio (Entity).

        // O formato do hash é definido na 5.6; um SHA-256 tem 64 caracteres em hexadecimal e 44 em Base64.
        builder.Property(s => s.HashDoTokenVigente).HasMaxLength(100);

        // D6: lista primitiva numa coluna JSON; a busca por um hash trocado examina só as sessões em vigor.
        builder.PrimitiveCollection<List<string>>(HashesTrocadosField).HasColumnName("HashesTrocados");

        builder.Ignore(s => s.ExpiraEm); // Calculado: AbertaEm + 12 horas (RN-ID-11).

        // D7: de duas renovações simultâneas da mesma sessão, só a primeira grava.
        builder.Property<byte[]>(RowVersionProperty).IsRowVersion();

        // Caminho normal da renovação: a busca pelo hash vigente.
        builder.HasIndex(s => s.HashDoTokenVigente).IsUnique();

        // Recorte das sessões em vigor: não encerradas e com menos de 12 horas (D6).
        builder.HasIndex(s => new { s.Encerrada, s.AbertaEm });

        // Restrict impede apagar um usuário com sessões; o índice da FK serve para encerrar todas as sessões dele (RN-ID-17).
        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(s => s.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
