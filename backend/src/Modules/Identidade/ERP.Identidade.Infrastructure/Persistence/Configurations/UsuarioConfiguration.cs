using ERP.Identidade.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Identidade.Infrastructure.Persistence.Configurations;

/// <summary>Tabela do usuário (D2 e D3 da atividade 5.5): e-mail único no sistema, sem diferença de caixa, em qualquer situação (RN-ID-05), e empresa existente por FK (RN-ID-06 · INV-ID-01).</summary>
internal sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    /// <summary>Unicidade sem diferença de caixa, com acento, sem depender da collation padrão do banco (RN-ID-05).</summary>
    /// <remarks>Cópia da PessoaConfiguration.CollationSemDiferencaDeCaixa, que a fronteira entre módulos impede de usar (D3): uma mudança é feita nas duas.</remarks>
    public const string CollationSemDiferencaDeCaixa = "Latin1_General_100_CI_AS";

    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");

        builder.HasKey(u => u.Id); // D2: Id clusterizado.
        builder.Property(u => u.Id).ValueGeneratedNever(); // O Id é gerado no domínio (Entity).

        builder.Property(u => u.Nome).HasMaxLength(150);
        builder.Property(u => u.Email).HasMaxLength(80).UseCollation(CollationSemDiferencaDeCaixa);

        // O formato versão 3 do PasswordHasher<T> tem 84 caracteres; a folga cobre uma troca de parâmetros (D3).
        builder.Property(u => u.HashDaSenha).HasMaxLength(200);

        // Sem filtro: o e-mail de um usuário bloqueado também conta (CA-ID-33).
        builder.HasIndex(u => u.Email).IsUnique();

        // Empresa não é apagada, é cancelada (RN-ID-15); Restrict impede apagar uma empresa com usuários.
        builder.HasOne<Empresa>()
            .WithMany()
            .HasForeignKey(u => u.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
